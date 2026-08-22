namespace Larcanum.JsonPath;

/// <summary>
/// A parsed JSONPath query: an ordered list of <see cref="JsonPathSegment"/>s to be applied to a root value.
/// </summary>
public sealed record JsonPathQuery(IReadOnlyList<JsonPathSegment> Segments)
{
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
        var initial = new List<TNode> { root };

        return Segments
            .Aggregate(initial, (nodes, segment) =>
            [
                .. nodes.SelectMany(node => segment.Apply(node, visitor))
            ]);
    }
}
