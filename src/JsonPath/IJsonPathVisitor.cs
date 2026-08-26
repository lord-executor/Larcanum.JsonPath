namespace Larcanum.JsonPath;

/// <summary>
/// Adapts a concrete JSON representation (such as <see cref="System.Text.Json.JsonElement"/> or
/// <see cref="System.Text.Json.Nodes.JsonNode"/>) so that <see cref="JsonPathQuery.Evaluate"/> can navigate it
/// without depending on any particular representation. Implement this interface to add JSONPath support
/// for a new JSON representation.
/// </summary>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
public interface IJsonPathVisitor<TNode>
{
    /// <summary>Determines whether <paramref name="node"/> is a JSON object, array, or neither.</summary>
    JsonPathNodeKind GetKind(TNode node);

    /// <summary>
    /// Attempts to get the value of the member named <paramref name="name"/> on an object <paramref name="node"/>.
    /// </summary>
    bool TryGetProperty(TNode node, string name, out TNode value);

    /// <summary>Gets the number of elements of an array <paramref name="node"/>.</summary>
    long GetArrayLength(TNode node);

    /// <summary>Gets the element at <paramref name="index"/> of an array <paramref name="node"/>.</summary>
    TNode GetArrayItem(TNode node, long index);

    /// <summary>Enumerates the members of an object <paramref name="node"/>, in document order.</summary>
    IEnumerable<KeyValuePair<string, TNode>> GetObjectMembers(TNode node);
}
