using System.Text.Json;
using System.Text.Json.Nodes;

namespace Larcanum.JsonPath.UnitTests;

[InheritsTests]
public class MovieTestsJsonNode : MovieTestsBase<JsonNode?>
{
    private JsonNode? _movies;

    protected override IJsonPathVisitor<JsonNode?> Visitor => JsonNodeVisitor.Instance;

    protected override List<JsonNode?> Query(JsonPathQuery query)
    {
        var movies = _movies ??= JsonSerializer.Deserialize<JsonNode>(MoviesJson.Value);
        return query.Evaluate(movies, Visitor);
    }

    protected override T Value<T>(JsonNode? node)
    {
        return node == null ? default! : node.GetValue<T>();
    }
}
