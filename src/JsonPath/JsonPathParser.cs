using System.Globalization;
using System.Text;

namespace Larcanum.JsonPath;

/// <summary>
/// A hand-written recursive-descent parser for the JSONPath grammar defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535">RFC 9535</see>.
/// </summary>
/// <remarks>
/// Filter selectors and function extensions (RFC 9535 Sections 2.3.5 and 2.4) are intentionally not
/// supported; a leading <c>?</c> in a bracketed selection produces a <see cref="JsonPathParseException"/>.
/// </remarks>
internal static class JsonPathParser
{
    public static JsonPathQuery Parse(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var pos = 0;
        if (path.Length == 0 || path[0] != '$')
        {
            throw new JsonPathParseException("A JSONPath query must start with the root identifier '$'.", 0);
        }

        pos = 1;
        var segments = new List<JsonPathSegment>();
        SkipWhitespace(path, ref pos);
        while (pos < path.Length)
        {
            segments.Add(ParseSegment(path, ref pos));
            SkipWhitespace(path, ref pos);
        }

        return new JsonPathQuery(segments);
    }

    private static JsonPathSegment ParseSegment(string s, ref int pos)
    {
        switch (Peek(s, pos))
        {
            case '.':
                pos++;
                if (Peek(s, pos) == '.')
                {
                    pos++;
                    return new DescendantSegment(ParseDotOrBracketSelectors(s, ref pos));
                }

                return new ChildSegment(ParseDotOrBracketSelectors(s, ref pos));

            case '[':
                return new ChildSegment(ParseBracketedSelection(s, ref pos));

            default:
                throw new JsonPathParseException("Expected a segment starting with '.', '..', or '['.", pos);
        }
    }

    private static List<JsonPathSelector> ParseDotOrBracketSelectors(string s, ref int pos)
    {
        switch (Peek(s, pos))
        {
            case '[':
                return ParseBracketedSelection(s, ref pos);

            case '*':
                pos++;
                return [WildcardSelector.Instance];

            default:
                return [new NameSelector(ParseMemberNameShorthand(s, ref pos))];
        }
    }

    private static List<JsonPathSelector> ParseBracketedSelection(string s, ref int pos)
    {
        pos++; // consume '['
        SkipWhitespace(s, ref pos);

        var selectors = new List<JsonPathSelector> { ParseSelector(s, ref pos) };
        SkipWhitespace(s, ref pos);
        while (Peek(s, pos) == ',')
        {
            pos++;
            SkipWhitespace(s, ref pos);
            selectors.Add(ParseSelector(s, ref pos));
            SkipWhitespace(s, ref pos);
        }

        if (Peek(s, pos) != ']')
        {
            throw new JsonPathParseException("Expected ',' or ']'.", pos);
        }

        pos++;
        return selectors;
    }

    private static JsonPathSelector ParseSelector(string s, ref int pos)
    {
        switch (Peek(s, pos))
        {
            case '"' or '\'':
                return new NameSelector(ParseStringLiteral(s, ref pos));

            case '*':
                pos++;
                return WildcardSelector.Instance;

            case '?':
                throw new JsonPathParseException("Filter selectors are not supported.", pos);

            case '-' or ':' or (>= '0' and <= '9'):
                return ParseIndexOrSlice(s, ref pos);

            default:
                throw new JsonPathParseException($"Unexpected character '{Peek(s, pos)}' in selector.", pos);
        }
    }

    private static JsonPathSelector ParseIndexOrSlice(string s, ref int pos)
    {
        int? start = null;
        if (Peek(s, pos) != ':')
        {
            start = ParseInt(s, ref pos);
        }

        SkipWhitespace(s, ref pos);
        if (Peek(s, pos) != ':')
        {
            if (start is not { } index)
            {
                throw new JsonPathParseException("Expected an integer or a slice.", pos);
            }

            return new IndexSelector(index);
        }

        pos++; // consume ':'
        SkipWhitespace(s, ref pos);

        int? end = null;
        if (Peek(s, pos) is not (':' or ']' or ','))
        {
            end = ParseInt(s, ref pos);
            SkipWhitespace(s, ref pos);
        }

        var step = 1;
        if (Peek(s, pos) == ':')
        {
            pos++;
            SkipWhitespace(s, ref pos);
            if (Peek(s, pos) is not (']' or ','))
            {
                step = ParseInt(s, ref pos);
                SkipWhitespace(s, ref pos);
            }
        }

        return new SliceSelector(start, end, step);
    }

    private static int ParseInt(string s, ref int pos)
    {
        var start = pos;
        var negative = false;
        if (Peek(s, pos) == '-')
        {
            negative = true;
            pos++;
        }

        if (pos >= s.Length || !IsAsciiDigit(s[pos]))
        {
            throw new JsonPathParseException("Expected an integer.", pos);
        }

        if (s[pos] == '0')
        {
            if (negative)
            {
                throw new JsonPathParseException("'-0' is not a valid integer.", start);
            }

            pos++;
        }
        else
        {
            while (pos < s.Length && IsAsciiDigit(s[pos]))
            {
                pos++;
            }
        }

        var text = s[start..pos];
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonPathParseException($"The integer '{text}' is out of the supported range.", start);
        }

        return value;
    }

    private static string ParseMemberNameShorthand(string s, ref int pos)
    {
        var start = pos;
        if (pos >= s.Length || !IsNameFirst(s[pos]))
        {
            throw new JsonPathParseException("Expected a member name, '*', or '['.", pos);
        }

        pos++;
        while (pos < s.Length && IsNameChar(s[pos]))
        {
            pos++;
        }

        return s[start..pos];
    }

    private static string ParseStringLiteral(string s, ref int pos)
    {
        var quote = s[pos];
        pos++;

        var sb = new StringBuilder();
        while (true)
        {
            if (pos >= s.Length)
            {
                throw new JsonPathParseException("Unterminated string literal.", pos);
            }

            var c = s[pos];
            if (c == quote)
            {
                pos++;
                break;
            }

            if (c == '\\')
            {
                pos++;
                sb.Append(ParseEscapeSequence(s, ref pos));
            }
            else if (c < 0x20)
            {
                throw new JsonPathParseException("Control characters must be escaped in string literals.", pos);
            }
            else
            {
                sb.Append(c);
                pos++;
            }
        }

        return sb.ToString();
    }

    private static char ParseEscapeSequence(string s, ref int pos)
    {
        if (pos >= s.Length)
        {
            throw new JsonPathParseException("Unterminated escape sequence.", pos);
        }

        var escape = s[pos];
        switch (escape)
        {
            case '"':
            case '\'':
            case '\\':
            case '/':
                pos++;
                return escape;

            case 'b':
                pos++;
                return '\b';

            case 'f':
                pos++;
                return '\f';

            case 'n':
                pos++;
                return '\n';

            case 'r':
                pos++;
                return '\r';

            case 't':
                pos++;
                return '\t';

            case 'u':
                pos++;
                return ParseUnicodeEscape(s, ref pos);

            default:
                throw new JsonPathParseException($"Invalid escape sequence '\\{escape}'.", pos);
        }
    }

    private static char ParseUnicodeEscape(string s, ref int pos)
    {
        if (pos + 4 > s.Length)
        {
            throw new JsonPathParseException("Invalid unicode escape sequence.", pos);
        }

        var hex = s.Substring(pos, 4);
        if (!ushort.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonPathParseException($"Invalid unicode escape sequence '\\u{hex}'.", pos);
        }

        pos += 4;
        return (char)value;
    }

    private static void SkipWhitespace(string s, ref int pos)
    {
        while (pos < s.Length && IsBlank(s[pos]))
        {
            pos++;
        }
    }

    private static char Peek(string s, int pos)
    {
        return pos < s.Length ? s[pos] : '\0';
    }

    private static bool IsBlank(char c)
    {
        return c is ' ' or '\t' or '\n' or '\r';
    }

    private static bool IsAsciiDigit(char c)
    {
        return c is >= '0' and <= '9';
    }

    private static bool IsNameFirst(char c)
    {
        return char.IsLetter(c) || c == '_' || c > 127;
    }

    private static bool IsNameChar(char c)
    {
        return IsNameFirst(c) || IsAsciiDigit(c);
    }
}
