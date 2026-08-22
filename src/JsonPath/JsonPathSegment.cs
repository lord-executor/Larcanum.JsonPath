namespace Larcanum.JsonPath;

/// <summary>
/// A single segment of a JSONPath query, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.5">RFC 9535 Section 2.5</see>.
/// </summary>
public abstract record JsonPathSegment(IReadOnlyList<JsonPathSelector> Selectors)
{
    public abstract IReadOnlyList<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor);

    protected List<TNode> ApplySelectors<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        return Selectors.SelectMany(s => s.Apply(node, visitor)).ToList();
    }
}
