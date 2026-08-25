namespace Larcanum.JsonPath.Filters;

/// <summary>
/// An expression of the RFC 9535 declared type <c>LogicalType</c>: something a filter selector can ask a
/// yes-or-no question with, evaluated once per candidate node.
/// </summary>
public interface IFilterExpression
{
    /// <summary>
    /// Evaluates this expression with <paramref name="current"/> as the current node, which the current node
    /// identifier <c>@</c> refers to.
    /// </summary>
    bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context);
}
