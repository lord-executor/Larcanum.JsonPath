using System.Text.Json;

namespace Larcanum.JsonPath;

/// <summary>
/// An <see cref="IJsonPathVisitor{TNode}"/> implementation for the immutable <see cref="JsonElement"/>
/// representation produced by parsing JSON text.
/// </summary>
public sealed class JsonElementVisitor : IJsonPathVisitor<JsonElement>
{
    public static readonly JsonElementVisitor Instance = new();

    private JsonElementVisitor()
    {
    }

    public JsonPathNodeKind GetKind(JsonElement node)
    {
        return node.ValueKind switch
        {
            JsonValueKind.Object => JsonPathNodeKind.Object,
            JsonValueKind.Array => JsonPathNodeKind.Array,
            _ => JsonPathNodeKind.Value,
        };
    }

    public bool TryGetProperty(JsonElement node, string name, out JsonElement value)
    {
        return node.TryGetProperty(name, out value);
    }

    public int GetArrayLength(JsonElement node)
    {
        return node.GetArrayLength();
    }

    public JsonElement GetArrayItem(JsonElement node, long index)
    {
        return node[(int)index];
    }

    public IEnumerable<KeyValuePair<string, JsonElement>> GetObjectMembers(JsonElement node)
    {
        foreach (var property in node.EnumerateObject())
        {
            yield return new KeyValuePair<string, JsonElement>(property.Name, property.Value);
        }
    }
}
