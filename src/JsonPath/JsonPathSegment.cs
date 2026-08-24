namespace Larcanum.JsonPath;

/// <summary>
/// A single segment of a JSONPath query, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.5">RFC 9535 Section 2.5</see>.
/// </summary>
public abstract class JsonPathSegment
{
    public IReadOnlyList<JsonPathSelector> Selectors { get; }

    protected JsonPathSegment(IReadOnlyList<JsonPathSelector> selectors)
    {
        Selectors = selectors;
    }

    public abstract IReadOnlyList<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor);

    protected List<JsonPathMatch<TNode>> ApplySelectors<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
        return Selectors.SelectMany(s => s.Apply(match, visitor)).ToList();
    }
}
