using System.Diagnostics.CodeAnalysis;

namespace Larcanum.JsonPath;

/// <summary>
/// The structural kind of a JSON value, as far as JSONPath evaluation is concerned.
/// </summary>
[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Mirrors System.Text.Json.JsonValueKind.Object.")]
public enum JsonPathNodeKind
{
    /// <summary>A JSON object.</summary>
    Object,

    /// <summary>A JSON array.</summary>
    Array,

    /// <summary>Any other JSON value (string, number, boolean, or null).</summary>
    Other,
}
