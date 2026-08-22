namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to the direct children of each input node.
/// </summary>
public sealed record ChildSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors)
{
    public override IReadOnlyList<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
        return ApplySelectors(match, visitor);
    }
}
