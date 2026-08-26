namespace Larcanum.JsonPath.Filters;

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
