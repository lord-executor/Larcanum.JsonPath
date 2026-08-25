using System.Text.RegularExpressions;

using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>length(ValueType) -> ValueType</c>: the number of Unicode scalar values in a string, elements in an
/// array, or members in an object; Nothing for anything else
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.4">RFC 9535 Section 2.4.4</see>).
/// </summary>
internal sealed class LengthFunction : JsonPathFunction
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

/// <summary>
/// <c>count(NodesType) -> ValueType</c>: how many nodes a query selected, without deduplication
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.5">RFC 9535 Section 2.4.5</see>).
/// </summary>
internal sealed class CountFunction : JsonPathFunction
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

/// <summary>
/// <c>value(NodesType) -> ValueType</c>: the value of the single selected node, or Nothing when the nodelist
/// does not hold exactly one
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.8">RFC 9535 Section 2.4.8</see>).
/// </summary>
internal sealed class ValueFunction : JsonPathFunction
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

/// <summary>
/// Shared behaviour of <see cref="MatchFunction"/> and <see cref="SearchFunction"/>, which differ only in
/// whether the pattern has to cover the whole string.
/// </summary>
internal abstract class RegexFunction : JsonPathFunction
{
    public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Logical;

    public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } =
        [JsonPathFunctionType.Value, JsonPathFunctionType.Value];

    /// <summary>Whether the pattern must match the entire input rather than any substring of it.</summary>
    protected abstract bool Anchored { get; }

    public override JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.ValueVisitor;

        // Anything that is not a pair of strings is false rather than an error, per Section 2.4.6: a filter
        // is a predicate over heterogeneous data and is not allowed to fail part-way through a query.
        if (!arguments[0].AsValue().TryGetString(visitor, out var input)
            || !arguments[1].AsValue().TryGetString(visitor, out var pattern))
        {
            return JsonPathFunctionValue<TNode>.FromLogical(false);
        }

        if (pattern.Length > context.Options.MaxRegexLength)
        {
            return JsonPathFunctionValue<TNode>.FromLogical(false);
        }

        var regex = RegexCache.Get(pattern, Anchored, context.Options.RegexTimeout);
        if (regex is null)
        {
            return JsonPathFunctionValue<TNode>.FromLogical(false);
        }

        try
        {
            return JsonPathFunctionValue<TNode>.FromLogical(regex.IsMatch(input));
        }
        catch (RegexMatchTimeoutException)
        {
            // Practically unreachable under NonBacktracking, which is linear in the input length, but the
            // timeout is kept as a backstop and a timed-out match counts as no match.
            return JsonPathFunctionValue<TNode>.FromLogical(false);
        }
    }
}

/// <summary>
/// <c>match(ValueType, ValueType) -> LogicalType</c>: whether the whole string matches the pattern
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.6">RFC 9535 Section 2.4.6</see>).
/// </summary>
internal sealed class MatchFunction : RegexFunction
{
    public override string Name => "match";

    protected override bool Anchored => true;
}

/// <summary>
/// <c>search(ValueType, ValueType) -> LogicalType</c>: whether any substring matches the pattern
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.7">RFC 9535 Section 2.4.7</see>).
/// </summary>
internal sealed class SearchFunction : RegexFunction
{
    public override string Name => "search";

    protected override bool Anchored => false;
}
