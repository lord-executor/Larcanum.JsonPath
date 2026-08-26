using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Larcanum.JsonPath;

/// <summary>
/// An <see cref="IJsonPathVisitor{TNode}"/> implementation for the mutable <see cref="JsonNode"/> DOM
/// representation.
/// </summary>
public sealed class JsonNodeVisitor : IJsonPathValueVisitor<JsonNode?>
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

    public long GetArrayLength(JsonNode? node)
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

    public JsonPathValueKind GetValueKind(JsonNode? node)
    {
        // A JSON null is a null reference in this representation rather than a node of its own.
        return node?.GetValueKind() switch
        {
            JsonValueKind.String => JsonPathValueKind.String,
            JsonValueKind.Number => JsonPathValueKind.Number,
            JsonValueKind.True or JsonValueKind.False => JsonPathValueKind.Boolean,
            _ => JsonPathValueKind.Null,
        };
    }

    public string GetString(JsonNode? node)
    {
        return node!.AsValue().TryGetValue<string>(out var value) ? value : node.ToString();
    }

    // A JsonValue can wrap either a JsonElement or any CLR numeric type, and TryGetValue only succeeds for
    // the type actually stored, so a number written as an int is not retrievable as a double directly.
    public double GetNumber(JsonNode? node)
    {
        var value = node!.AsValue();
        if (value.TryGetValue<double>(out var number))
        {
            return number;
        }

        if (value.TryGetValue<long>(out var integer))
        {
            return integer;
        }

        if (value.TryGetValue<decimal>(out var dec))
        {
            return (double)dec;
        }

        return double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture);
    }

    public bool GetBoolean(JsonNode? node)
    {
        return node!.AsValue().GetValue<bool>();
    }
}
