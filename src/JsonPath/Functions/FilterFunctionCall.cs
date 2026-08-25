using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// A call to a function extension. The same node serves in both positions the grammar allows a
/// <c>function-expr</c> to appear in - as a test on its own, and as an operand of a comparison - with the
/// parser having already checked that the function's declared return type fits the position it was used in.
/// </summary>
public sealed class FilterFunctionCall : IFilterExpression, IFilterComparable
{
    private readonly IReadOnlyList<FilterFunctionArgument> _arguments;

    internal FilterFunctionCall(IJsonPathFunction function, IReadOnlyList<FilterFunctionArgument> arguments)
    {
        Function = function;
        _arguments = arguments;
    }

    public IJsonPathFunction Function { get; }

    /// <summary>The number of arguments the call was written with, which always matches the function's arity.</summary>
    public int ArgumentCount => _arguments.Count;

    public bool Test<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return Invoke(current, context).AsLogical();
    }

    public JsonPathValue<TNode> Evaluate<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return Invoke(current, context).AsValue();
    }

    internal JsonPathFunctionValue<TNode> Invoke<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        var arguments = new JsonPathFunctionValue<TNode>[_arguments.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            arguments[i] = _arguments[i].Evaluate(current, context);
        }

        return Function.Invoke(arguments, context);
    }
}
