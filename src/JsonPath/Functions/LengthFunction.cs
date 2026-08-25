namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>length(ValueType) -> ValueType</c>: the number of Unicode scalar values in a string, elements in an
/// array, or members in an object; Nothing for anything else
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.4">RFC 9535 Section 2.4.4</see>).
/// </summary>
public class LengthFunction : JsonPathFunction
{
    public override string Name => "length";

    public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Value;

    public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Value];

    public override JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.ValueVisitor;
        var value = arguments[0].AsValue();

        if (value.TryGetString(visitor, out var text))
        {
            return JsonPathFunctionValue<TNode>.FromNumber(CountScalarValues(text));
        }

        if (value.TryGetNode(out var node))
        {
            switch (visitor.GetKind(node))
            {
                case JsonPathNodeKind.Array:
                    return JsonPathFunctionValue<TNode>.FromNumber(visitor.GetArrayLength(node));

                case JsonPathNodeKind.Object:
                    return JsonPathFunctionValue<TNode>.FromNumber(visitor.GetObjectMembers(node).Count());
            }
        }

        return JsonPathFunctionValue<TNode>.Nothing;
    }

    /// <summary>
    /// Counts Unicode scalar values, not UTF-16 code units, so a single emoji has length 1 rather than 2.
    /// </summary>
    private static int CountScalarValues(string text)
    {
        var count = 0;
        foreach (var _ in text.EnumerateRunes())
        {
            count++;
        }

        return count;
    }
}
