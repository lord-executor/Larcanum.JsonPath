namespace Larcanum.JsonPath.Filters;

/// <summary>
/// The negation <c>!</c>, which the grammar allows only in front of a parenthesised expression or a test
/// expression - never in front of a comparison, so <c>!@.a == 1</c> is a syntax error rather than a negation.
/// </summary>
public sealed class FilterLogicalNot : IFilterExpression
{
    public FilterLogicalNot(IFilterExpression operand)
    {
        ArgumentNullException.ThrowIfNull(operand);

        Operand = operand;
    }

    public IFilterExpression Operand { get; }

    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return !Operand.Test(current, context);
    }
}
