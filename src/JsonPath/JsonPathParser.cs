using System.Globalization;
using System.Text;

namespace Larcanum.JsonPath;

/// <summary>
/// A handwritten recursive-descent parser for the JSONPath grammar defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535">RFC 9535</see>.
/// </summary>
/// <remarks>
/// Filter selectors and function extensions (RFC 9535 Sections 2.3.5 and 2.4) are opt-in: unless
/// <see cref="JsonPathOptions.AllowFilterSelectors"/> is set, a leading <c>?</c> in a bracketed selection
/// produces a <see cref="JsonPathParseException"/>.
/// </remarks>
internal sealed partial class JsonPathParser
{
    /// <summary>
    /// The largest magnitude an index or slice bound may have, being the I-JSON interoperable integer range
    /// of RFC 9535 Section 2.1: -(2^53)+1 through (2^53)-1.
    /// </summary>
    private const long MaxInteroperableInteger = 9007199254740991;

    private readonly JsonPathOptions _options;

    public JsonPathParser(JsonPathOptions options)
    {
        _options = options;
    }

    public JsonPathQuery Parse(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        _depth = 0;

        var reader = new PathReader(path);
        if (reader.Peek() != '$')
        {
            throw new JsonPathParseException("A JSONPath query must start with the root identifier '$'.", reader.Position);
        }

        reader.Advance();
        var segments = new List<JsonPathSegment>();
        while (true)
        {
            // segments = *(S segment): blank space may only precede a segment, so a query cannot end with
            // it. The whitespace is therefore consumed only once a segment is known to follow.
            var beforeSegment = reader.Position;
            reader.SkipWhitespace();
            if (reader.IsAtEnd)
            {
                if (reader.Position != beforeSegment)
                {
                    throw new JsonPathParseException("A JSONPath query must not end with blank space.", beforeSegment);
                }

                break;
            }

            segments.Add(ParseSegment(reader));
        }

        return new JsonPathQuery(segments, _options);
    }

    private JsonPathSegment ParseSegment(PathReader reader)
    {
        switch (reader.Peek())
        {
            case '.':
                reader.Advance();
                if (reader.Peek() == '.')
                {
                    reader.Advance();
                    return new DescendantSegment(ParseDotOrBracketSelectors(reader));
                }

                return new ChildSegment(ParseDotOrBracketSelectors(reader));

            case '[':
                return new ChildSegment(ParseBracketedSelection(reader));

            default:
                throw new JsonPathParseException("Expected a segment starting with '.', '..', or '['.", reader.Position);
        }
    }

    private List<JsonPathSelector> ParseDotOrBracketSelectors(PathReader reader)
    {
        switch (reader.Peek())
        {
            case '[':
                return ParseBracketedSelection(reader);

            case '*':
                reader.Advance();
                return [WildcardSelector.Instance];

            default:
                return [new NameSelector(ParseMemberNameShorthand(reader))];
        }
    }

    private List<JsonPathSelector> ParseBracketedSelection(PathReader reader)
    {
        reader.Advance(); // consume '['
        reader.SkipWhitespace();

        var selectors = new List<JsonPathSelector> { ParseSelector(reader) };
        reader.SkipWhitespace();
        while (reader.Peek() == ',')
        {
            reader.Advance();
            reader.SkipWhitespace();
            selectors.Add(ParseSelector(reader));
            reader.SkipWhitespace();
        }

        if (reader.Peek() != ']')
        {
            throw new JsonPathParseException("Expected ',' or ']'.", reader.Position);
        }

        reader.Advance();
        return selectors;
    }

    private JsonPathSelector ParseSelector(PathReader reader)
    {
        switch (reader.Peek())
        {
            case '"' or '\'':
                return new NameSelector(ParseStringLiteral(reader));

            case '*':
                reader.Advance();
                return WildcardSelector.Instance;

            case '?':
                if (!_options.AllowFilterSelectors)
                {
                    throw new JsonPathParseException(
                        "Filter selectors are not enabled; set JsonPathOptions.AllowFilterSelectors to enable them.",
                        reader.Position);
                }

                return ParseFilterSelector(reader);

            case '-' or ':' or (>= '0' and <= '9'):
                return ParseIndexOrSlice(reader);

            default:
                throw new JsonPathParseException($"Unexpected character '{reader.Peek()}' in selector.", reader.Position);
        }
    }

    private static JsonPathSelector ParseIndexOrSlice(PathReader reader)
    {
        long? start = null;
        if (reader.Peek() != ':')
        {
            start = ParseInt(reader);
        }

        reader.SkipWhitespace();
        if (reader.Peek() != ':')
        {
            if (start is not { } index)
            {
                throw new JsonPathParseException("Expected an integer or a slice.", reader.Position);
            }

            return new IndexSelector(index);
        }

        reader.Advance(); // consume ':'
        reader.SkipWhitespace();

        long? end = null;
        if (reader.Peek() is not (':' or ']' or ','))
        {
            end = ParseInt(reader);
            reader.SkipWhitespace();
        }

        var step = 1L;
        if (reader.Peek() == ':')
        {
            reader.Advance();
            reader.SkipWhitespace();
            if (reader.Peek() is not (']' or ','))
            {
                step = ParseInt(reader);
                reader.SkipWhitespace();
            }
        }

        return new SliceSelector(start, end, step);
    }

    /// <summary>
    /// Parses an <c>int</c> of the grammar. Indices are 64-bit rather than 32-bit because the RFC's
    /// interoperable range reaches 2^53, well past <see cref="int.MaxValue"/>, and a query is allowed to name
    /// an index far larger than any array it is applied to.
    /// </summary>
    private static long ParseInt(PathReader reader)
    {
        var start = reader.Position;
        var negative = false;
        if (reader.Peek() == '-')
        {
            negative = true;
            reader.Advance();
        }

        if (!reader.IsAsciiDigit())
        {
            throw new JsonPathParseException("Expected an integer.", reader.Position);
        }

        if (reader.Peek() == '0')
        {
            if (negative)
            {
                throw new JsonPathParseException("'-0' is not a valid integer.", start);
            }

            reader.Advance();
        }
        else
        {
            while (reader.IsAsciiDigit())
            {
                reader.Advance();
            }
        }

        var text = reader.ReadFrom(start);
        if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
            || long.Abs(value) > MaxInteroperableInteger)
        {
            throw new JsonPathParseException($"The integer '{text}' is outside the interoperable range.", start);
        }

        return value;
    }

    private static string ParseMemberNameShorthand(PathReader reader)
    {
        var start = reader.Position;
        if (!reader.IsNameFirst())
        {
            throw new JsonPathParseException("Expected a member name, '*', or '['.", reader.Position);
        }

        reader.Advance();
        while (reader.IsNameChar())
        {
            reader.Advance();
        }

        return reader.ReadFrom(start);
    }

    private static string ParseStringLiteral(PathReader reader)
    {
        var quote = reader.Read();
        var contentStart = reader.Position;
        StringBuilder? sb = null;

        while (true)
        {
            if (reader.IsAtEnd)
            {
                throw new JsonPathParseException("Unterminated string literal.", reader.Position);
            }

            var c = reader.Peek();
            if (c == quote)
            {
                var text = sb?.ToString() ?? reader.ReadFrom(contentStart);
                reader.Advance();
                return text;
            }

            if (c == '\\')
            {
                sb ??= new StringBuilder().Append(reader.ReadFrom(contentStart));
                reader.Advance();
                AppendEscapeSequence(reader, quote, sb);
            }
            else if (c < 0x20)
            {
                throw new JsonPathParseException("Control characters must be escaped in string literals.", reader.Position);
            }
            else
            {
                sb?.Append(c);
                reader.Advance();
            }
        }
    }

    /// <summary>
    /// Decodes one escape sequence. Which quote character may be escaped depends on which one opened the
    /// literal: the grammar has separate <c>double-quoted</c> and <c>single-quoted</c> rules, so both
    /// <c>"\'"</c> and <c>'\"'</c> are malformed.
    /// </summary>
    private static void AppendEscapeSequence(PathReader reader, char quote, StringBuilder sb)
    {
        if (reader.IsAtEnd)
        {
            throw new JsonPathParseException("Unterminated escape sequence.", reader.Position);
        }

        var escape = reader.Read();
        switch (escape)
        {
            case '"' or '\'' when escape != quote:
                throw new JsonPathParseException(
                    $"'\\{escape}' is not a valid escape sequence inside a string opened with {quote}.",
                    reader.Position);

            case '"':
            case '\'':
            case '\\':
            case '/':
                sb.Append(escape);
                break;

            case 'b':
                sb.Append('\b');
                break;

            case 'f':
                sb.Append('\f');
                break;

            case 'n':
                sb.Append('\n');
                break;

            case 'r':
                sb.Append('\r');
                break;

            case 't':
                sb.Append('\t');
                break;

            case 'u':
                AppendUnicodeEscape(reader, sb);
                break;

            default:
                throw new JsonPathParseException($"Invalid escape sequence '\\{escape}'.", reader.Position);
        }
    }

    /// <summary>
    /// Decodes a <c>\uXXXX</c> escape, requiring surrogates to form well-formed pairs: a high surrogate must
    /// be followed by an escape holding a low surrogate, and a low surrogate may never stand alone. Without
    /// this a query could name a member whose name is not well-formed Unicode at all.
    /// </summary>
    private static void AppendUnicodeEscape(PathReader reader, StringBuilder sb)
    {
        var value = ReadFourHexDigits(reader);

        if (char.IsLowSurrogate(value))
        {
            throw new JsonPathParseException("A low surrogate must be preceded by a high surrogate.", reader.Position);
        }

        if (!char.IsHighSurrogate(value))
        {
            sb.Append(value);
            return;
        }

        if (!reader.StartsWith("\\u"))
        {
            throw new JsonPathParseException("A high surrogate must be followed by a low surrogate.", reader.Position);
        }

        reader.Advance(2);
        var low = ReadFourHexDigits(reader);
        if (!char.IsLowSurrogate(low))
        {
            throw new JsonPathParseException("A high surrogate must be followed by a low surrogate.", reader.Position);
        }

        sb.Append(value).Append(low);
    }

    private static char ReadFourHexDigits(PathReader reader)
    {
        if (reader.Position + 4 > reader.Length)
        {
            throw new JsonPathParseException("Invalid unicode escape sequence.", reader.Position);
        }

        var hex = reader.ReadCount(4);
        if (!ushort.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonPathParseException($"Invalid unicode escape sequence '\\u{hex}'.", reader.Position);
        }

        reader.Advance(4);
        return (char)value;
    }
}
