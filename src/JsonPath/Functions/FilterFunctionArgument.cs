using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// One argument of a <see cref="FilterFunctionCall"/>, bound at parse time to the declared type of the
/// parameter it fills so that evaluating it cannot pick the wrong interpretation.
/// </summary>
/// <remarks>
/// The same piece of syntax means different things in different parameter positions: <c>@.a</c> passed where
/// <c>NodesType</c> is expected is a nodelist, while the same text passed where <c>ValueType</c> is expected
/// is the value of the single node it selects. Deciding that once, while parsing, keeps the ambiguity out of
/// evaluation entirely.
/// </remarks>
internal sealed class FilterFunctionArgument
{
    private readonly JsonPathFunctionType _type;
    private readonly IFilterComparable? _comparable;
    private readonly IFilterExpression? _expression;
    private readonly FilterQuery? _query;
    private readonly FilterFunctionCall? _call;

    private FilterFunctionArgument(
        JsonPathFunctionType type,
        IFilterComparable? comparable,
        IFilterExpression? expression,
        FilterQuery? query,
        FilterFunctionCall? call)
    {
        _type = type;
        _comparable = comparable;
        _expression = expression;
        _query = query;
        _call = call;
    }

    public static FilterFunctionArgument ForValue(IFilterComparable comparable)
    {
        return new FilterFunctionArgument(JsonPathFunctionType.Value, comparable, null, null, null);
    }

    public static FilterFunctionArgument ForLogical(IFilterExpression expression)
    {
        return new FilterFunctionArgument(JsonPathFunctionType.Logical, null, expression, null, null);
    }

    public static FilterFunctionArgument ForNodes(FilterQuery query)
    {
        return new FilterFunctionArgument(JsonPathFunctionType.Nodes, null, null, query, null);
    }

    /// <summary>
    /// A nested call passed to a <c>NodesType</c> parameter, which only a custom function can return since
    /// none of the built-ins do.
    /// </summary>
    public static FilterFunctionArgument ForNodesFunction(FilterFunctionCall call)
    {
        return new FilterFunctionArgument(JsonPathFunctionType.Nodes, null, null, null, call);
    }

    public JsonPathFunctionValue<TNode> Evaluate<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        switch (_type)
        {
            case JsonPathFunctionType.Value:
                return JsonPathFunctionValue<TNode>.FromValue(_comparable!.Evaluate(current, context));

            case JsonPathFunctionType.Logical:
                return JsonPathFunctionValue<TNode>.FromLogical(_expression!.Test(current, context));

            default:
                return _query is not null
                    ? JsonPathFunctionValue<TNode>.FromNodes(_query.Select(current, context))
                    : _call!.Invoke(current, context);
        }
    }
}
