namespace Larcanum.JsonPath;

/// <summary>
/// Selects a single array element by its zero-based index. Negative indices count from the end of the array.
/// </summary>
public sealed class IndexSelector : JsonPathSelector
{
    private readonly int _index;
    
    public IndexSelector(int index)
    {
        _index = index;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
        if (visitor.GetKind(match.Node) != JsonPathNodeKind.Array)
        {
            yield break;
        }

        var length = visitor.GetArrayLength(match.Node);
        var i = _index < 0 ? length + _index : _index;
        if (i >= 0 && i < length)
        {
            // The resolved, non-negative index is what goes into the path: a Normalized Path counts from
            // the start of the array even when the query did not (RFC 9535 Section 2.7).
            yield return new JsonPathMatch<TNode>(match.Path.Append(i), visitor.GetArrayItem(match.Node, i));
        }
    }
}
