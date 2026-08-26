namespace Larcanum.JsonPath.Filters;

/// <summary>
/// Compares two operands with one of the six comparison operators
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.2.2">RFC 9535 Section 2.3.5.2.2</see>).
/// </summary>
public sealed class FilterComparison : IFilterExpression
{
    public FilterComparison(IFilterComparable left, FilterComparisonOperator op, IFilterComparable right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        Left = left;
        Operator = op;
        Right = right;
    }

    public IFilterComparable Left { get; }

    public FilterComparisonOperator Operator { get; }

    public IFilterComparable Right { get; }

    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return JsonPathValueComparer.Compare(
            Operator,
            Left.Evaluate(current, context),
            Right.Evaluate(current, context),
            context.ValueVisitor);
    }
}
