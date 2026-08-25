namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>count(NodesType) -> ValueType</c>: how many nodes a query selected, without deduplication
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.5">RFC 9535 Section 2.4.5</see>).
/// </summary>
public class CountFunction : JsonPathFunction
{
    public override string Name => "count";

    public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Value;

    public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Nodes];

    public override JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context)
    {
        return JsonPathFunctionValue<TNode>.FromNumber(arguments[0].AsNodes().Count);
    }
}
