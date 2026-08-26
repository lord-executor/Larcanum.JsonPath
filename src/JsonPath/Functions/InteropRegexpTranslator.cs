using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// Validates a pattern against the I-Regexp grammar of
/// <see href="https://datatracker.ietf.org/doc/html/rfc9485">RFC 9485</see> and rewrites it into the
/// equivalent .NET regular expression.
/// </summary>
/// <remarks>
/// I-Regexp is a deliberately small subset, and .NET's dialect is a superset with different meanings for
/// some of the same syntax, so handing a pattern straight to <see cref="System.Text.RegularExpressions.Regex"/>
/// would quietly change what it matches. Three differences matter:
/// <list type="bullet">
/// <item><c>.</c> excludes CR as well as LF in I-Regexp, while .NET's excludes only LF.</item>
/// <item><c>^</c> and <c>$</c> are ordinary characters in I-Regexp - the grammar has no anchors at all - but
/// are metacharacters in .NET, so they are escaped rather than passed through.</item>
/// <item>Multi-character escapes (<c>\d</c>, <c>\w</c>, <c>\s</c> and their complements), backreferences and
/// look-around are not in the grammar, so they are rejected instead of silently accepted.</item>
/// </list>
/// </remarks>
internal static class InteropRegexpTranslator
{
    // SingleCharEsc = "\" ( %x28-2B / "-" / "." / "?" / %x5B-5E / "n" / "r" / "t" / %x7B-7D )
    private const string SingleCharEscapes = "()*+-.?[\\]^nrt{|}";

    /// <summary>
    /// The translation of <c>.</c>, which matches one Unicode scalar value. .NET regular expressions run
    /// over UTF-16 code units, so a bare <c>[^\r\n]</c> would match half of a surrogate pair and make
    /// <c>a.b</c> fail against a string whose middle character lives outside the BMP. The surrogate-pair
    /// alternative therefore comes first.
    /// </summary>
    private const string AnyCodePoint = "(?:[\\uD800-\\uDBFF][\\uDC00-\\uDFFF]|[^\\r\\n])";

    // NormalChar covers everything except the metacharacters, so this is the complement rather than a list
    // of the ABNF's allowed ranges.
    private const string MetaCharacters = "()*+.?[\\]{|}";

    private static readonly HashSet<string> UnicodeCategories = new(StringComparer.Ordinal)
    {
        "L", "Lu", "Ll", "Lt", "Lm", "Lo",
        "M", "Mn", "Mc", "Me",
        "N", "Nd", "Nl", "No",
        "P", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po",
        "Z", "Zs", "Zl", "Zp",
        "S", "Sm", "Sc", "Sk", "So",
        "C", "Cc", "Cf", "Co", "Cn",
    };

    /// <summary>
    /// Translates <paramref name="pattern"/>, returning <see langword="false"/> if it is not a valid
    /// I-Regexp. RFC 9535 Section 2.4.6 makes an unusable pattern a false result rather than an error,
    /// because the pattern may come from the queried document rather than from the query.
    /// </summary>
    public static bool TryTranslate(string pattern, [NotNullWhen(true)] out string? translated)
    {
        try
        {
            translated = Translate(pattern);
            return true;
        }
        catch (FormatException)
        {
            translated = null;
            return false;
        }
    }

    private static string Translate(string pattern)
    {
        var result = new StringBuilder(pattern.Length + 8);
        var index = 0;
        var quantifiable = false;

        while (index < pattern.Length)
        {
            var c = pattern[index];
            switch (c)
            {
                case '.':
                    result.Append(AnyCodePoint);
                    index++;
                    quantifiable = true;
                    break;

                case '\\':
                    index = AppendEscape(pattern, index, result);
                    quantifiable = true;
                    break;

                case '[':
                    index = AppendCharClass(pattern, index, result);
                    quantifiable = true;
                    break;

                case '(':
                    // atom = ... / ( "(" i-regexp ")" ): plain grouping only, so no "(?" constructs.
                    if (index + 1 < pattern.Length && pattern[index + 1] == '?')
                    {
                        throw Invalid();
                    }

                    result.Append('(');
                    index++;
                    quantifiable = false;
                    break;

                case ')':
                    result.Append(')');
                    index++;
                    quantifiable = true;
                    break;

                case '|':
                    result.Append('|');
                    index++;
                    quantifiable = false;
                    break;

                case '*' or '+' or '?':
                    // piece = atom [ quantifier ] - one quantifier, and never a lazy "??" or "*?".
                    if (!quantifiable)
                    {
                        throw Invalid();
                    }

                    result.Append(c);
                    index++;
                    quantifiable = false;
                    break;

                case '{':
                    if (!quantifiable)
                    {
                        throw Invalid();
                    }

                    index = AppendRangeQuantifier(pattern, index, result);
                    quantifiable = false;
                    break;

                case ']' or '}':
                    throw Invalid();

                // Anchors, spelled with \A and \z rather than passed through: .NET's '$' also matches just
                // before a trailing newline, which would let match() accept a string it should reject.
                case '^':
                    result.Append("\\A");
                    index++;
                    quantifiable = false;
                    break;

                case '$':
                    result.Append("\\z");
                    index++;
                    quantifiable = false;
                    break;

                default:
                    result.Append(c);
                    index++;
                    quantifiable = true;
                    break;
            }
        }

        return result.ToString();
    }

    private static int AppendEscape(string pattern, int index, StringBuilder result)
    {
        if (index + 1 >= pattern.Length)
        {
            throw Invalid();
        }

        var escaped = pattern[index + 1];
        if (escaped is 'p' or 'P')
        {
            return AppendCategoryEscape(pattern, index, result);
        }

        if (!SingleCharEscapes.Contains(escaped, StringComparison.Ordinal))
        {
            // Catches \d \w \s and their complements, backreferences such as \1, and anything else.
            throw Invalid();
        }

        result.Append('\\').Append(escaped);
        return index + 2;
    }

    // catEsc = "\p{" charProp "}" / complEsc = "\P{" charProp "}", where charProp is a Unicode general
    // category. Unicode blocks, which XSD allows, are not part of I-Regexp.
    private static int AppendCategoryEscape(string pattern, int index, StringBuilder result)
    {
        if (index + 2 >= pattern.Length || pattern[index + 2] != '{')
        {
            throw Invalid();
        }

        var close = pattern.IndexOf('}', index + 3);
        if (close < 0)
        {
            throw Invalid();
        }

        var category = pattern[(index + 3)..close];
        if (!UnicodeCategories.Contains(category))
        {
            throw Invalid();
        }

        result.Append(pattern, index, close - index + 1);
        return close + 1;
    }

    // charClassExpr = "[" [ "^" ] ( "-" / CCE1 ) *CCE1 [ "-" ] "]"
    private static int AppendCharClass(string pattern, int index, StringBuilder result)
    {
        result.Append('[');
        index++;

        if (index < pattern.Length && pattern[index] == '^')
        {
            result.Append('^');
            index++;
        }

        var empty = true;
        while (true)
        {
            if (index >= pattern.Length)
            {
                throw Invalid();
            }

            var c = pattern[index];
            if (c == ']')
            {
                if (empty)
                {
                    throw Invalid();
                }

                result.Append(']');
                return index + 1;
            }

            if (c == '\\')
            {
                index = AppendEscape(pattern, index, result);
            }
            else if (c == '[')
            {
                // CCchar excludes '[', so it has to be written as "\[" inside a class.
                throw Invalid();
            }
            else
            {
                // '.' is an ordinary character inside a class in both dialects, so it is not rewritten here.
                result.Append(c);
                index++;
            }

            empty = false;
        }
    }

    // range-quantifier = "{" QuantExact [ "," [ QuantExact ] ] "}"
    private static int AppendRangeQuantifier(string pattern, int index, StringBuilder result)
    {
        var close = pattern.IndexOf('}', index);
        if (close < 0)
        {
            throw Invalid();
        }

        var body = pattern[(index + 1)..close];
        var comma = body.IndexOf(',', StringComparison.Ordinal);
        if (comma < 0)
        {
            RequireDigits(body);
        }
        else
        {
            RequireDigits(body[..comma]);
            var upper = body[(comma + 1)..];
            if (upper.Length > 0)
            {
                RequireDigits(upper);
            }
        }

        result.Append('{').Append(body).Append('}');
        return close + 1;
    }

    private static void RequireDigits(string text)
    {
        if (text.Length == 0)
        {
            throw Invalid();
        }

        foreach (var c in text)
        {
            if (c is < '0' or > '9')
            {
                throw Invalid();
            }
        }
    }

    private static FormatException Invalid()
    {
        return new FormatException("The pattern is not a valid I-Regexp.");
    }
}
