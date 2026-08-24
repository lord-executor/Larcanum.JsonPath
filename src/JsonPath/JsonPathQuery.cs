namespace Larcanum.JsonPath;

/// <summary>
/// A parsed JSONPath query: an ordered list of <see cref="JsonPathSegment"/>s to be applied to a root value.
/// </summary>
public sealed class JsonPathQuery
{
    private readonly bool _requiresValueVisitor;

    public JsonPathQuery(IReadOnlyList<JsonPathSegment> segments) : this(segments, JsonPathOptions.Default)
    {
    }

    public JsonPathQuery(IReadOnlyList<JsonPathSegment> segments, JsonPathOptions options)
    {
        ArgumentNullException.ThrowIfNull(segments);
        ArgumentNullException.ThrowIfNull(options);

        Segments = segments;
        Options = options;
        _requiresValueVisitor = segments.Any(segment => segment.Selectors.Any(selector => selector.RequiresValueVisitor));
    }

    public IReadOnlyList<JsonPathSegment> Segments { get; }

    /// <summary>The options this query was parsed with, which also govern how it is evaluated.</summary>
    public JsonPathOptions Options { get; }

    /// <summary>
    /// Parses a JSONPath query string using <see cref="JsonPathOptions.Default"/>, as defined by
    /// <see href="https://datatracker.ietf.org/doc/html/rfc9535">RFC 9535</see>.
    /// </summary>
    /// <exception cref="JsonPathParseException">The query string is not a syntactically valid JSONPath query.</exception>
    public static JsonPathQuery Parse(string path)
    {
        return Parse(path, JsonPathOptions.Default);
    }

    /// <summary>
    /// Parses a JSONPath query string using the given <paramref name="options"/>, which determine among other
    /// things whether filter selectors are accepted.
    /// </summary>
    /// <exception cref="JsonPathParseException">The query string is not a syntactically valid JSONPath query.</exception>
    public static JsonPathQuery Parse(string path, JsonPathOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new JsonPathParser(options).Parse(path);
    }

    /// <summary>
    /// Evaluates this query against the given <paramref name="root"/> using the passed <paramref name="visitor"/> and
    /// returns the resulting node list, as defined by <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.5">RFC 9535 Section 2.5</see>.
    /// </summary>
    public List<TNode> Evaluate<TNode>(TNode root, IJsonPathVisitor<TNode> visitor)
    {
        return EvaluateWithPaths(root, visitor)
            .Select(match => match.Node)
            .ToList();
    }

    /// <summary>
    /// Evaluates this query like <see cref="Evaluate{TNode}"/> does, but pairs every node of the resulting
    /// node list with the <see cref="NormalizedPath"/> that identifies where in <paramref name="root"/> it was
    /// found, as defined by <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.7">RFC 9535 Section 2.7</see>.
    /// </summary>
    /// <exception cref="NotSupportedException">
    /// This query contains a filter selector but <paramref name="visitor"/> does not implement
    /// <see cref="IJsonPathValueVisitor{TNode}"/>.
    /// </exception>
    public List<JsonPathMatch<TNode>> EvaluateWithPaths<TNode>(TNode root, IJsonPathVisitor<TNode> visitor)
    {
        var context = new JsonPathEvaluationContext<TNode>(root, visitor, Options);
        if (_requiresValueVisitor)
        {
            // Fail here, once, with the offending visitor named, rather than from deep inside the first
            // comparison a filter expression happens to perform.
            _ = context.ValueVisitor;
        }

        var initial = new List<JsonPathMatch<TNode>> { new(NormalizedPath.Root, root) };

        return Segments
            .Aggregate(initial, (matches, segment) =>
            [
                .. matches.SelectMany(match => segment.Apply(match, context))
            ]);
    }
}
