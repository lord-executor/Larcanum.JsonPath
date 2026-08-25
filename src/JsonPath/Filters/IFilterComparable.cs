namespace Larcanum.JsonPath.Filters;

/// <summary>
/// An expression of the RFC 9535 declared type <c>ValueType</c>: something that can stand on either side of a
/// comparison, yielding a JSON value or <see cref="JsonPathValue{TNode}.Nothing"/>.
/// </summary>
public interface IFilterComparable
{
    /// <summary>
    /// Evaluates this operand with <paramref name="current"/> as the current node, which the current node
    /// identifier <c>@</c> refers to.
    /// </summary>
    JsonPathValue<TNode> Evaluate<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context);
}
