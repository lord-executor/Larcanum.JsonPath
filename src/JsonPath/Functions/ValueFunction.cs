using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>value(NodesType) -> ValueType</c>: the value of the single selected node, or Nothing when the nodelist
/// does not hold exactly one
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.8">RFC 9535 Section 2.4.8</see>).
/// </summary>
public class ValueFunction : JsonPathFunction
{
    public override string Name => "value";

    public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Value;

    public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Nodes];

    public override JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context)
    {
        var nodes = arguments[0].AsNodes();

        return nodes.Count == 1
            ? JsonPathFunctionValue<TNode>.FromValue(JsonPathValue<TNode>.FromNode(nodes[0].Node))
            : JsonPathFunctionValue<TNode>.Nothing;
    }
}
