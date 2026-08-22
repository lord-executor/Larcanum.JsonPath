namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to each input node and, recursively, to every descendant of that node.
/// </summary>
public sealed record DescendantSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors)
{
    /// <summary>
    /// Preorder, depth-first traversal: the selectors are applied to a node before its descendants
    /// are visited, per RFC 9535 Section 2.5.2.2. Implemented with an explicit stack rather than
    /// recursion, since unbounded input nesting could otherwise be used to exhaust the call stack
    /// (RFC 9535 Section 4.1).
    /// </summary>
    public override IReadOnlyList<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        var selected = new List<TNode>();
        var pending = new Stack<TNode>();
        pending.Push(node);

        while (pending.TryPop(out var current))
        {
            selected.AddRange(ApplySelectors(current, visitor));

            switch (visitor.GetKind(current))
            {
                case JsonPathNodeKind.Array:
                    var length = visitor.GetArrayLength(current);
                    for (var i = length - 1; i >= 0; i--)
                    {
                        pending.Push(visitor.GetArrayItem(current, i));
                    }

                    break;

                case JsonPathNodeKind.Object:
                    foreach (var member in visitor.GetObjectMembers(current).Reverse())
                    {
                        pending.Push(member.Value);
                    }

                    break;
            }
        }

        return selected;
    }
}
