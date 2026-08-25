namespace Larcanum.JsonPath.Filters;

/// <summary>
/// A query embedded in a filter expression, either relative to the current node (<c>@.price</c>) or absolute
/// against the root of the queried document (<c>$.limit</c>), per
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.1">RFC 9535 Section 2.3.5.1</see>.
/// </summary>
/// <remarks>
/// The same syntax serves two roles, which is why this type implements both filter interfaces. On its own it
/// is an existence test yielding true when it selects at least one node; as the operand of a comparison it
/// must additionally be a <see cref="IsSingular">singular</see> query, and then stands for the value of the
/// single node it selects, or for Nothing when it selects none.
/// </remarks>
public sealed class FilterQuery : IFilterExpression, IFilterComparable
{
    public FilterQuery(bool isRelative, IReadOnlyList<JsonPathSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);

        IsRelative = isRelative;
        Segments = segments;
        IsSingular = segments.All(IsSingularSegment);
    }

    /// <summary>Whether this query starts at the current node (<c>@</c>) rather than at the root (<c>$</c>).</summary>
    public bool IsRelative { get; }

    public IReadOnlyList<JsonPathSegment> Segments { get; }

    /// <summary>
    /// Whether this query can select at most one node, which is what the RFC calls a singular query: every
    /// segment is a child segment holding exactly one name or index selector.
    /// </summary>
    public bool IsSingular { get; }

    /// <summary>Evaluates this query to its nodelist.</summary>
    public List<JsonPathMatch<TNode>> Select<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        var matches = new List<JsonPathMatch<TNode>>
        {
            IsRelative ? current : new JsonPathMatch<TNode>(NormalizedPath.Root, context.Root),
        };

        foreach (var segment in Segments)
        {
            if (matches.Count == 0)
            {
                break;
            }

            matches = matches.SelectMany(match => segment.Apply(match, context)).ToList();
        }

        return matches;
    }

    /// <summary>
    /// A query used on its own is an existence test: true when it selects at least one node, regardless of
    /// what those nodes contain (RFC 9535 Section 2.3.5.2.1).
    /// </summary>
    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return Select(current, context).Count > 0;
    }

    public JsonPathValue<TNode> Evaluate<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        var matches = Select(current, context);

        return matches.Count == 1 ? JsonPathValue<TNode>.FromNode(matches[0].Node) : JsonPathValue<TNode>.Nothing;
    }

    // singular-query-segments = *(S (name-segment / index-segment)), so anything that could select more than
    // one node - a descendant segment, a wildcard, a slice, or a union of selectors - disqualifies the query.
    private static bool IsSingularSegment(JsonPathSegment segment)
    {
        return segment is ChildSegment { Selectors.Count: 1 } child
            && child.Selectors[0] is NameSelector or IndexSelector;
    }
}
