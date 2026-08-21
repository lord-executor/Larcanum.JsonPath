namespace Larcanum.JsonPath;

/// <summary>
/// A single selector within a JSONPath segment, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3">RFC 9535 Section 2.3</see>.
/// </summary>
public abstract record JsonPathSelector
{
    public abstract IEnumerable<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor);
}
