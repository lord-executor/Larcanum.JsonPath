using System.Text.Json.Nodes;

namespace Larcanum.JsonPath;

/// <summary>
/// An <see cref="IJsonPathVisitor{TNode}"/> implementation for the mutable <see cref="JsonNode"/> DOM
/// representation.
/// </summary>
public sealed class JsonNodeVisitor : IJsonPathVisitor<JsonNode?>
{
    public static readonly JsonNodeVisitor Instance = new();

    private JsonNodeVisitor()
    {
    }

    public JsonPathNodeKind GetKind(JsonNode? node)
    {
        return node switch
        {
            JsonObject => JsonPathNodeKind.Object,
            JsonArray => JsonPathNodeKind.Array,
            _ => JsonPathNodeKind.Value,
        };
    }

    public bool TryGetProperty(JsonNode? node, string name, out JsonNode? value)
    {
        if (node is JsonObject obj)
        {
            return obj.TryGetPropertyValue(name, out value);
        }

        value = null;
        return false;
    }

    public int GetArrayLength(JsonNode? node)
    {
        return node is JsonArray array ? array.Count : 0;
    }

    public JsonNode? GetArrayItem(JsonNode? node, long index)
    {
        return ((JsonArray)node!)[(int)index];
    }

    public IEnumerable<KeyValuePair<string, JsonNode?>> GetObjectMembers(JsonNode? node)
    {
        return node is JsonObject obj ? obj : [];
    }
}
