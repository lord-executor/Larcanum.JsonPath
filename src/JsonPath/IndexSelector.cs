namespace Larcanum.JsonPath;

/// <summary>
/// Selects a single array element by its zero-based index. Negative indices count from the end of the array.
/// </summary>
public sealed class IndexSelector : JsonPathSelector
{
    /// <summary>
    /// The index this selector looks for, which may be negative. It is 64-bit because RFC 9535 admits any
    /// index up to 2^53, which a query may name even when no array is remotely that long.
    /// </summary>
    public long Index { get; }

    public IndexSelector(long index)
    {
        Index = index;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        if (visitor.GetKind(match.Node) != JsonPathNodeKind.Array)
        {
            yield break;
        }

        var length = visitor.GetArrayLength(match.Node);
        var index = Index < 0 ? length + Index : Index;
        if (index >= 0 && index < length)
        {
            // The resolved, non-negative index is what goes into the path: a Normalized Path counts from
            // the start of the array even when the query did not (RFC 9535 Section 2.7). Having passed the
            // bounds check it necessarily fits in an int.
            yield return new JsonPathMatch<TNode>(match.Path.Append(index), visitor.GetArrayItem(match.Node, index));
        }
    }
}
