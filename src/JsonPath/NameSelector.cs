namespace Larcanum.JsonPath;

/// <summary>
/// Selects the value of the object member with the given <paramref name="Name"/>.
/// </summary>
public sealed record NameSelector(string Name) : JsonPathSelector
{
    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
        if (visitor.GetKind(match.Node) == JsonPathNodeKind.Object && visitor.TryGetProperty(match.Node, Name, out var value))
        {
            yield return new JsonPathMatch<TNode>(match.Path.Append(Name), value);
        }
    }
}
