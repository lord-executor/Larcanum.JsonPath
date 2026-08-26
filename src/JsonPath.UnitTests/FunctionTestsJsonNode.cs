using System.Text.Json;
using System.Text.Json.Nodes;

namespace Larcanum.JsonPath.UnitTests;

[InheritsTests]
public class FunctionTestsJsonNode : FunctionTestsBase<JsonNode?>
{
    protected override List<JsonNode?> Query(string json, string path)
    {
        var document = JsonSerializer.Deserialize<JsonNode>(json);

        return JsonPathQuery.Parse(path, FilterTestOptions.Enabled).Evaluate(document, JsonNodeVisitor.Instance);
    }

    protected override T Value<T>(JsonNode? node)
    {
        return node == null ? default! : node.GetValue<T>();
    }
}
