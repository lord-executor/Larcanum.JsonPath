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
