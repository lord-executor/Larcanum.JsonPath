namespace Larcanum.JsonPath;

/// <summary>
/// A forward-only cursor over a JSONPath query string. Used by <see cref="JsonPathParser"/> so that parsing
/// methods operate on a single stateful reader instead of threading a <c>(string, ref int)</c> pair through
/// every call.
/// </summary>
internal sealed class PathReader
{
    private readonly string _path;

    public PathReader(string path)
    {
        _path = path;
        Position = 0;
    }

    /// <summary>The zero-based offset of the character that <see cref="Peek"/> would return next.</summary>
    public int Position { get; private set; }

    /// <summary>The total length of the query string being read.</summary>
    public int Length => _path.Length;

    /// <summary>Whether the cursor has moved past the end of the query string.</summary>
    public bool IsAtEnd => Position >= _path.Length;

    /// <summary>Returns the character at the current position without consuming it, or <c>'\0'</c> at the end of input.</summary>
    public char Peek()
    {
        return Position < _path.Length ? _path[Position] : '\0';
    }

    /// <summary>Moves the cursor forward by one character.</summary>
    public void Advance()
    {
        Position++;
    }

    /// <summary>Moves the cursor forward by <paramref name="count"/> characters.</summary>
    public void Advance(int count)
    {
        Position += count;
    }

    /// <summary>Returns the character at the current position and advances past it.</summary>
    public char Read()
    {
        var c = Peek();
        Advance();
        return c;
    }

    /// <summary>Returns the substring of the query string from <paramref name="start"/> up to the current position.</summary>
    public string ReadFrom(int start)
    {
        return _path[start..Position];
    }

    /// <summary>
    /// Returns the substring of the query string starting at the current position with the given <paramref name="length"/>
    /// </summary>
    public string ReadCount(int length)
    {
        return _path.Substring(Position, length);
    }

    /// <summary>Advances the cursor past any run of blank space, as defined by RFC 9535's <c>B</c> rule.</summary>
    public void SkipWhitespace()
    {
        while (IsBlank())
        {
            Advance();
        }
    }

    private bool IsBlank()
    {
        var c = Peek();
        return c is ' ' or '\t' or '\n' or '\r';
    }

    public bool IsAsciiDigit()
    {
        var c = Peek();
        return c is >= '0' and <= '9';
    }

    public bool IsNameFirst()
    {
        var c = Peek();
        return char.IsLetter(c) || c == '_' || c > 127;
    }

    public bool IsNameChar()
    {
        return IsNameFirst() || IsAsciiDigit();
    }
}
