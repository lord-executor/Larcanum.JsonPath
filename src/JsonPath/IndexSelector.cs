namespace Larcanum.JsonPath;

/// <summary>
/// Selects a single array element by its zero-based <paramref name="Index"/>. Negative indices count
/// from the end of the array.
/// </summary>
public sealed record IndexSelector(int Index) : JsonPathSelector
{
    public override IEnumerable<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        if (visitor.GetKind(node) != JsonPathNodeKind.Array)
        {
            yield break;
        }

        var length = visitor.GetArrayLength(node);
        var i = Index < 0 ? length + Index : Index;
        if (i >= 0 && i < length)
        {
            yield return visitor.GetArrayItem(node, i);
        }
    }
}
