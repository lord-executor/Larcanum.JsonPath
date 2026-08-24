using System.Text.Json;

namespace Larcanum.JsonPath.UnitTests;

[InheritsTests]
public class FilterTestsJsonElement : FilterTestsBase<JsonElement>
{
    protected override List<JsonElement> Query(string json, string path)
    {
        var document = JsonSerializer.Deserialize<JsonElement>(json);

        return JsonPathQuery.Parse(path, FilterTestOptions.Enabled).Evaluate(document, JsonElementVisitor.Instance);
    }

    protected override T Value<T>(JsonElement node)
    {
        return node.Deserialize<T>()!;
    }
}
