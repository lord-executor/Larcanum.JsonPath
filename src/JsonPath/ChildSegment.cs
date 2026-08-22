namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to the direct children of each input node.
/// </summary>
public sealed record ChildSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors)
{
    public override IReadOnlyList<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        return ApplySelectors(node, visitor);
    }
}
