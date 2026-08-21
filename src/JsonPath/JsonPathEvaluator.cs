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
            ApplySelector(selector, node, visitor, results);
        }
    }

    private static void ApplySelector<TNode>(
        JsonPathSelector selector,
        TNode node,
        IJsonPathVisitor<TNode> visitor,
        List<TNode> results)
    {
        switch (selector)
        {
            case NameSelector name:
                if (visitor.GetKind(node) == JsonPathNodeKind.Object && visitor.TryGetProperty(node, name.Name, out var value))
                {
                    results.Add(value);
                }

                break;

            case WildcardSelector:
                ApplyWildcard(node, visitor, results);
                break;

            case IndexSelector index:
                ApplyIndex(index, node, visitor, results);
                break;

            case SliceSelector slice:
                ApplySlice(slice, node, visitor, results);
                break;

            default:
                throw new NotSupportedException($"Unsupported selector type '{selector.GetType()}'.");
        }
    }

    private static void ApplyWildcard<TNode>(TNode node, IJsonPathVisitor<TNode> visitor, List<TNode> results)
    {
        switch (visitor.GetKind(node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(node);
                for (var i = 0; i < length; i++)
                {
                    results.Add(visitor.GetArrayItem(node, i));
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(node))
                {
                    results.Add(member.Value);
                }

                break;
        }
    }

    private static void ApplyIndex<TNode>(IndexSelector index, TNode node, IJsonPathVisitor<TNode> visitor, List<TNode> results)
    {
        if (visitor.GetKind(node) != JsonPathNodeKind.Array)
        {
            return;
        }

        var length = visitor.GetArrayLength(node);
        var i = index.Index < 0 ? length + index.Index : index.Index;
        if (i >= 0 && i < length)
        {
            results.Add(visitor.GetArrayItem(node, i));
        }
    }

    private static void ApplySlice<TNode>(SliceSelector slice, TNode node, IJsonPathVisitor<TNode> visitor, List<TNode> results)
    {
        if (visitor.GetKind(node) != JsonPathNodeKind.Array)
        {
            return;
        }

        var length = visitor.GetArrayLength(node);
        foreach (var i in SliceIndices(slice, length))
        {
            results.Add(visitor.GetArrayItem(node, i));
        }
    }

    // The bounds/iteration algorithm defined by RFC 9535 Section 2.3.4.2.2.
    private static IEnumerable<int> SliceIndices(SliceSelector slice, int length)
    {
        var step = slice.Step;
        if (step == 0)
        {
            yield break;
        }

        var (lower, upper) = SliceBounds(slice.Start, slice.End, step, length);
        if (step > 0)
        {
            for (var i = lower; i < upper; i += step)
            {
                yield return i;
            }
        }
        else
        {
            for (var i = upper; i > lower; i += step)
            {
                yield return i;
            }
        }
    }

    private static (int Lower, int Upper) SliceBounds(int? start, int? end, int step, int length)
    {
        int Normalize(int i)
        {
            return i < 0 ? length + i : i;
        }

        if (step >= 0)
        {
            var lower = start is { } s ? Clamp(Normalize(s), 0, length) : 0;
            var upper = end is { } e ? Clamp(Normalize(e), 0, length) : length;
            return (lower, upper);
        }
        else
        {
            var upper = start is { } s ? Clamp(Normalize(s), -1, length - 1) : length - 1;
            var lower = end is { } e ? Clamp(Normalize(e), -1, length - 1) : -1;
            return (lower, upper);
        }
    }

    private static int Clamp(int i, int min, int max)
    {
        return i < min ? min : i > max ? max : i;
    }
}
