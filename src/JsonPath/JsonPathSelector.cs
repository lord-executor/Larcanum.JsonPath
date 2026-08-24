namespace Larcanum.JsonPath;

/// <summary>
/// A single selector within a JSONPath segment, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3">RFC 9535 Section 2.3</see>.
/// </summary>
public abstract class JsonPathSelector
{
    /// <summary>
    /// Whether evaluating this selector requires an <see cref="IJsonPathValueVisitor{TNode}"/> rather than a
    /// plain <see cref="IJsonPathVisitor{TNode}"/>, which is the case for filter selectors because they read
    /// JSON values rather than only navigating structure.
    /// </summary>
    public virtual bool RequiresValueVisitor => false;

    /// <summary>
    /// Applies this selector to <paramref name="match"/>, returning one match per selected child, each
    /// carrying the <see cref="NormalizedPath"/> of <paramref name="match"/> extended by the step that
    /// selected it.
    /// </summary>
    public abstract IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context);
}
