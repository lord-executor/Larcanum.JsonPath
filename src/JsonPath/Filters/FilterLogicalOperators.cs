namespace Larcanum.JsonPath.Filters;

/// <summary>
/// The disjunction <c>||</c>, which binds less tightly than <see cref="FilterLogicalAnd"/>.
/// </summary>
public sealed class FilterLogicalOr : IFilterExpression
{
    public FilterLogicalOr(IFilterExpression left, IFilterExpression right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        Left = left;
        Right = right;
    }

    public IFilterExpression Left { get; }

    public IFilterExpression Right { get; }

    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return Left.Test(current, context) || Right.Test(current, context);
    }
}

/// <summary>
/// The conjunction <c>&amp;&amp;</c>, which binds more tightly than <see cref="FilterLogicalOr"/>.
/// </summary>
public sealed class FilterLogicalAnd : IFilterExpression
{
    public FilterLogicalAnd(IFilterExpression left, IFilterExpression right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        Left = left;
        Right = right;
    }

    public IFilterExpression Left { get; }

    public IFilterExpression Right { get; }

    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return Left.Test(current, context) && Right.Test(current, context);
    }
}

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
