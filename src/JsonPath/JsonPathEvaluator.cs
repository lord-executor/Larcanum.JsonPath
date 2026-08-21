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
        var initial = new List<TNode> { root };

        return query.Segments
            .Aggregate(initial, (nodes, segment) =>
                nodes
                    .SelectMany(node => segment.Apply(node, visitor))
                    .ToList());
    }
}
