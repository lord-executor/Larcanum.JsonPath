namespace Larcanum.JsonPath;

/// <summary>
/// Extends <see cref="IJsonPathVisitor{TNode}"/> with the ability to read the actual value of a node that is
/// neither an object nor an array. Filter expressions (RFC 9535 Section 2.3.5) compare and test JSON values,
/// so a visitor must implement this interface for a query containing a filter selector to be evaluated
/// against its representation.
/// </summary>
/// <remarks>
/// This is deliberately a separate interface rather than additional members on
/// <see cref="IJsonPathVisitor{TNode}"/>: an existing visitor keeps working unchanged for every query that
/// does not use a filter, and opts in to filter support by implementing these four members.
/// </remarks>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
public interface IJsonPathValueVisitor<TNode> : IJsonPathVisitor<TNode>
{
    /// <summary>
    /// Determines which kind of JSON value <paramref name="node"/> is. Only called for nodes whose
    /// <see cref="IJsonPathVisitor{TNode}.GetKind"/> is <see cref="JsonPathNodeKind.Value"/>.
    /// </summary>
    JsonPathValueKind GetValueKind(TNode node);

    /// <summary>Gets the value of a node whose <see cref="GetValueKind"/> is <see cref="JsonPathValueKind.String"/>.</summary>
    string GetString(TNode node);

    /// <summary>
    /// Gets the value of a node whose <see cref="GetValueKind"/> is <see cref="JsonPathValueKind.Number"/>.
    /// </summary>
    /// <remarks>
    /// JSON numbers are modelled as <see cref="double"/>, so integers beyond 2^53 lose precision. RFC 9535
    /// Section 2.3.5.2.2 leaves the comparison of such non-interoperable numbers implementation-specific.
    /// </remarks>
    double GetNumber(TNode node);

    /// <summary>Gets the value of a node whose <see cref="GetValueKind"/> is <see cref="JsonPathValueKind.Boolean"/>.</summary>
    bool GetBoolean(TNode node);
}
