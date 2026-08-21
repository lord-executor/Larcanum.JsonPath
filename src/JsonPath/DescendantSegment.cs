namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to each input node and, recursively, to every descendant of that node.
/// </summary>
public sealed record DescendantSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors)
{
    public override IReadOnlyList<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        var selected = new List<TNode>();
        ApplyInternal(node, visitor, selected);
        return selected;
    }

    /// <summary>
    /// Preorder, depth-first traversal: the selectors are applied to a node before its descendants
    /// are visited, per RFC 9535 Section 2.5.2.2.
    /// </summary>
    private void ApplyInternal<TNode>(TNode node, IJsonPathVisitor<TNode> visitor, List<TNode> selected)
    {
        selected.AddRange(ApplySelectors(node, visitor));

        switch (visitor.GetKind(node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(node);
                for (var i = 0; i < length; i++)
                {
                    ApplyInternal(visitor.GetArrayItem(node, i), visitor, selected);
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(node))
                {
                    ApplyInternal(member.Value, visitor, selected);
                }

                break;
        }
    }
}
