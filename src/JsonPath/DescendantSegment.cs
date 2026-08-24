namespace Larcanum.JsonPath;

/// <summary>
/// Applies its selectors to each input node and, recursively, to every descendant of that node.
/// </summary>
public sealed class DescendantSegment : JsonPathSegment
{
    public DescendantSegment(IReadOnlyList<JsonPathSelector> selectors) : base(selectors)
    {
    }

    /// <summary>
    /// Preorder, depth-first traversal: the selectors are applied to a node before its descendants
    /// are visited, per RFC 9535 Section 2.5.2.2. Implemented with an explicit stack rather than
    /// recursion, since unbounded input nesting could otherwise be used to exhaust the call stack
    /// (RFC 9535 Section 4.1).
    /// </summary>
    public override IReadOnlyList<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        var selected = new List<JsonPathMatch<TNode>>();
        var pending = new Stack<JsonPathMatch<TNode>>();
        pending.Push(match);

        while (pending.TryPop(out var current))
        {
            selected.AddRange(ApplySelectors(current, context));

            switch (visitor.GetKind(current.Node))
            {
                case JsonPathNodeKind.Array:
                    var length = visitor.GetArrayLength(current.Node);
                    for (var i = length - 1; i >= 0; i--)
                    {
                        pending.Push(new JsonPathMatch<TNode>(current.Path.Append(i), visitor.GetArrayItem(current.Node, i)));
                    }

                    break;

                case JsonPathNodeKind.Object:
                    foreach (var member in visitor.GetObjectMembers(current.Node).Reverse())
                    {
                        pending.Push(new JsonPathMatch<TNode>(current.Path.Append(member.Key), member.Value));
                    }

                    break;
            }
        }

        return selected;
    }
}
