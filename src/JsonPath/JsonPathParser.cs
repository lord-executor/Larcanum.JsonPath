using System.Globalization;
using System.Text;

namespace Larcanum.JsonPath;

/// <summary>
/// A handwritten recursive-descent parser for the JSONPath grammar defined by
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

        var reader = new PathReader(path);
        if (reader.Peek() != '$')
        {
            throw new JsonPathParseException("A JSONPath query must start with the root identifier '$'.", reader.Position);
        }

        reader.Advance();
        var segments = new List<JsonPathSegment>();
        reader.SkipWhitespace();
        while (!reader.IsAtEnd)
        {
            segments.Add(ParseSegment(reader));
            reader.SkipWhitespace();
        }

        return new JsonPathQuery(segments);
    }

    private static JsonPathSegment ParseSegment(PathReader reader)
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

    private static List<JsonPathSelector> ParseDotOrBracketSelectors(PathReader reader)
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

    private static List<JsonPathSelector> ParseBracketedSelection(PathReader reader)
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

    private static JsonPathSelector ParseSelector(PathReader reader)
    {
        switch (reader.Peek())
        {
            case '"' or '\'':
                return new NameSelector(ParseStringLiteral(reader));

            case '*':
                reader.Advance();
                return WildcardSelector.Instance;

            case '?':
                throw new JsonPathParseException("Filter selectors are not supported.", reader.Position);

            case '-' or ':' or (>= '0' and <= '9'):
                return ParseIndexOrSlice(reader);

            default:
                throw new JsonPathParseException($"Unexpected character '{reader.Peek()}' in selector.", reader.Position);
        }
    }

    private static JsonPathSelector ParseIndexOrSlice(PathReader reader)
    {
        int? start = null;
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

        int? end = null;
        if (reader.Peek() is not (':' or ']' or ','))
        {
            end = ParseInt(reader);
            reader.SkipWhitespace();
        }

        var step = 1;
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

    private static int ParseInt(PathReader reader)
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
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonPathParseException($"The integer '{text}' is out of the supported range.", start);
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
                sb.Append(ParseEscapeSequence(reader));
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

    private static char ParseEscapeSequence(PathReader reader)
    {
        if (reader.IsAtEnd)
        {
            throw new JsonPathParseException("Unterminated escape sequence.", reader.Position);
        }

        var escape = reader.Read();
        switch (escape)
        {
            case '"':
            case '\'':
            case '\\':
            case '/':
                return escape;

            case 'b':
                return '\b';

            case 'f':
                return '\f';

            case 'n':
                return '\n';

            case 'r':
                return '\r';

            case 't':
                return '\t';

            case 'u':
                return ParseUnicodeEscape(reader);

            default:
                throw new JsonPathParseException($"Invalid escape sequence '\\{escape}'.", reader.Position);
        }
    }

    private static char ParseUnicodeEscape(PathReader reader)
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
