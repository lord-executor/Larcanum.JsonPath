namespace Larcanum.JsonPath;

/// <summary>
/// A parsed JSONPath query: an ordered list of <see cref="JsonPathSegment"/>s to be applied to a root value.
/// </summary>
public sealed class JsonPathQuery
{
    public IReadOnlyList<JsonPathSegment> Segments { get; }

    public JsonPathQuery(IReadOnlyList<JsonPathSegment> segments)
    {
        Segments = segments;
    }

    /// <summary>
    /// Parses a JSONPath query string, as defined by
    /// <see href="https://datatracker.ietf.org/doc/html/rfc9535">RFC 9535</see>.
    /// </summary>
    /// <exception cref="JsonPathParseException">The query string is not a syntactically valid JSONPath query.</exception>
    public static JsonPathQuery Parse(string path)
    {
        return JsonPathParser.Parse(path);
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
    public List<JsonPathMatch<TNode>> EvaluateWithPaths<TNode>(TNode root, IJsonPathVisitor<TNode> visitor)
    {
        var initial = new List<JsonPathMatch<TNode>> { new(NormalizedPath.Root, root) };

        return Segments
            .Aggregate(initial, (matches, segment) =>
            [
                .. matches.SelectMany(match => segment.Apply(match, visitor))
            ]);
    }
}
