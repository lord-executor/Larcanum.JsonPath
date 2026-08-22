namespace Larcanum.JsonPath;

/// <summary>
/// Thrown when a JSONPath query string does not conform to the RFC 9535 grammar.
/// </summary>
public sealed class JsonPathParseException : FormatException
{
    /// <summary>
    /// The zero-based character offset within the query string at which the error was detected.
    /// </summary>
    public int Position { get; }

    public JsonPathParseException()
    {
    }

    public JsonPathParseException(string message)
        : base(message)
    {
    }

    public JsonPathParseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public JsonPathParseException(string message, int position)
        : base($"{message} (at position {position})")
    {
        Position = position;
    }
}
