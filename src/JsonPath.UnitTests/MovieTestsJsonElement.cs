using System.Text.Json;

namespace Larcanum.JsonPath.UnitTests;

[InheritsTests]
public class MovieTestsJsonElement : MovieTestsBase<JsonElement>
{
    private JsonElement? _movies;

    protected override IJsonPathVisitor<JsonElement> Visitor => JsonElementVisitor.Instance;

    protected override List<JsonElement> Query(JsonPathQuery query)
    {
        var movies = _movies ??= JsonSerializer.Deserialize<JsonElement>(MoviesJson.Value);
        return query.Evaluate(movies, Visitor);
    }

    protected override T Value<T>(JsonElement node)
    {
        return node.Deserialize<T>()!;
    }
}
