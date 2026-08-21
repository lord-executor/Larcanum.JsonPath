namespace Larcanum.JsonPath;

/// <summary>
/// Evaluates a <see cref="JsonPathQuery"/> against a root value, using an <see cref="IJsonPathVisitor{TNode}"/>
/// to navigate whatever JSON representation <typeparamref name="TNode"/> is.
/// </summary>
public static class JsonPathEvaluator
{
    /// <summary>
    /// Evaluates <paramref name="query"/> against <paramref name="root"/> and returns the resulting node list,
    /// as defined by <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.5">RFC 9535 Section 2.5</see>.
    /// </summary>
    public static List<TNode> Evaluate<TNode>(JsonPathQuery query, TNode root, IJsonPathVisitor<TNode> visitor)
    {
        var current = new List<TNode> { root };
        foreach (var segment in query.Segments)
        {
            var next = new List<TNode>();
            foreach (var node in current)
            {
                ApplySegment(segment, node, visitor, next);
            }

            current = next;
        }

        return current;
    }

    private static void ApplySegment<TNode>(
        JsonPathSegment segment,
        TNode node,
        IJsonPathVisitor<TNode> visitor,
        List<TNode> results)
    {
        switch (segment)
        {
            case ChildSegment child:
                ApplySelectors(child.Selectors, node, visitor, results);
                break;

            case DescendantSegment descendant:
                ApplyDescendant(descendant.Selectors, node, visitor, results);
                break;

            default:
                throw new NotSupportedException($"Unsupported segment type '{segment.GetType()}'.");
        }
    }

    // Preorder, depth-first traversal: the selectors are applied to a node before its descendants
    // are visited, per RFC 9535 Section 2.5.2.2.
    private static void ApplyDescendant<TNode>(
        IReadOnlyList<JsonPathSelector> selectors,
        TNode node,
        IJsonPathVisitor<TNode> visitor,
        List<TNode> results)
    {
        ApplySelectors(selectors, node, visitor, results);

        switch (visitor.GetKind(node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(node);
                for (var i = 0; i < length; i++)
                {
                    ApplyDescendant(selectors, visitor.GetArrayItem(node, i), visitor, results);
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(node))
                {
                    ApplyDescendant(selectors, member.Value, visitor, results);
                }

                break;
        }
    }

    private static void ApplySelectors<TNode>(
        IReadOnlyList<JsonPathSelector> selectors,
        TNode node,
        IJsonPathVisitor<TNode> visitor,
        List<TNode> results)
    {
        foreach (var selector in selectors)
        {
            results.AddRange(selector.Apply(node, visitor));
        }
    }
}
