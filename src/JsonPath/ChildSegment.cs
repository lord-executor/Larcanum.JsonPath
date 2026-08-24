namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to the direct children of each input node.
/// </summary>
public sealed class ChildSegment : JsonPathSegment
{
    public ChildSegment(IReadOnlyList<JsonPathSelector> selectors) : base(selectors)
    {
    }

    public override IReadOnlyList<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        return ApplySelectors(match, context);
    }
}
