using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// The set of function extensions a query may call, looked up by name while the query is parsed.
/// </summary>
/// <remarks>
/// Instances are immutable; <see cref="With"/> returns a new registry rather than modifying this one, so a
/// registry shared through <see cref="JsonPathOptions.Functions"/> cannot change underneath a parse in
/// progress.
/// </remarks>
public sealed class JsonPathFunctionRegistry
{
    private readonly FrozenDictionary<string, IJsonPathFunction> _functions;

    public JsonPathFunctionRegistry(IEnumerable<IJsonPathFunction> functions)
    {
        ArgumentNullException.ThrowIfNull(functions);

        var byName = new Dictionary<string, IJsonPathFunction>(StringComparer.Ordinal);
        foreach (var function in functions)
        {
            ValidateName(function.Name);
            byName[function.Name] = function;
        }

        _functions = byName.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>The five function extensions defined by RFC 9535 Sections 2.4.4 through 2.4.8.</summary>
    public static JsonPathFunctionRegistry Default { get; } = new(
    [
        new LengthFunction(),
        new CountFunction(),
        new MatchFunction(),
        new SearchFunction(),
        new ValueFunction(),
    ]);

    /// <summary>The names of every registered function, in no particular order.</summary>
    public IEnumerable<string> Names => _functions.Keys;

    /// <summary>
    /// Returns a new registry holding this registry's functions plus <paramref name="functions"/>, where a
    /// added function replaces a registered one of the same name.
    /// </summary>
    public JsonPathFunctionRegistry With(params IEnumerable<IJsonPathFunction> functions)
    {
        ArgumentNullException.ThrowIfNull(functions);

        return new JsonPathFunctionRegistry([.. _functions.Values, .. functions]);
    }

    /// <summary>
    /// Looks a function up by name. The lookup is case-sensitive, because the grammar admits only lower-case
    /// letters in a function name in the first place.
    /// </summary>
    public bool TryGet(string name, [MaybeNullWhen(false)] out IJsonPathFunction function)
    {
        return _functions.TryGetValue(name, out function);
    }

    private static void ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        // function-name = function-name-first *function-name-char
        if (name[0] is not (>= 'a' and <= 'z'))
        {
            throw new ArgumentException(
                $"'{name}' is not a valid function name: it must start with a lower-case ASCII letter.", nameof(name));
        }

        foreach (var c in name)
        {
            if (c is not ((>= 'a' and <= 'z') or '_' or (>= '0' and <= '9')))
            {
                throw new ArgumentException(
                    $"'{name}' is not a valid function name: '{c}' is not a lower-case ASCII letter, digit or underscore.",
                    nameof(name));
            }
        }
    }
}
