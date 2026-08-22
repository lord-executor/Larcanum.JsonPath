namespace Larcanum.JsonPath;

/// <summary>
/// A single selector within a JSONPath segment, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3">RFC 9535 Section 2.3</see>.
/// </summary>
public abstract record JsonPathSelector
{
    /// <summary>
    /// Applies this selector to <paramref name="match"/>, returning one match per selected child, each
    /// carrying the <see cref="NormalizedPath"/> of <paramref name="match"/> extended by the step that
    /// selected it.
    /// </summary>
    public abstract IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor);
}
