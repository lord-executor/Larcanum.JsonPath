using System.Diagnostics.CodeAnalysis;

namespace Larcanum.JsonPath;

/// <summary>
/// The type of a JSON value that is neither an object nor an array, as far as filter expressions are
/// concerned. Complements <see cref="JsonPathNodeKind"/>, which only distinguishes the two structural kinds.
/// </summary>
[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Models JSON types that just so happen to be called string and number")]
public enum JsonPathValueKind
{
    /// <summary>A JSON string.</summary>
    String,

    /// <summary>A JSON number.</summary>
    Number,

    /// <summary>The JSON literal <c>true</c> or <c>false</c>.</summary>
    Boolean,

    /// <summary>The JSON literal <c>null</c>.</summary>
    Null,
}
