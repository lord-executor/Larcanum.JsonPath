using System.Text.RegularExpressions;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// Shared behaviour of <see cref="MatchFunction"/> and <see cref="SearchFunction"/>, which differ only in
/// whether the pattern has to cover the whole string.
/// </summary>
public abstract class RegexFunction : IJsonPathFunction
{
    public abstract string Name { get; }

    public JsonPathFunctionType ReturnType => JsonPathFunctionType.Logical;

    public IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } =
        [JsonPathFunctionType.Value, JsonPathFunctionType.Value];

    /// <summary>Whether the pattern must match the entire input rather than any substring of it.</summary>
    protected abstract bool Anchored { get; }

    public JsonPathFunctionValue<TNode> Invoke<TNode>(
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

        var regex = context.Options.RegexCache.GetOrCreate(pattern, Anchored, context.Options.RegexTimeout);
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
