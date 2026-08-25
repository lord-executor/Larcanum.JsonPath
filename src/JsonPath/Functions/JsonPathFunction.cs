namespace Larcanum.JsonPath.Functions;

/// <summary>
/// A function extension usable inside filter expressions, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4">RFC 9535 Section 2.4</see>.
/// </summary>
/// <remarks>
/// Derive from this type to add a custom function, then register it through
/// <see cref="JsonPathFunctionRegistry"/> and hand that registry to <see cref="JsonPathOptions.Functions"/>.
/// <para>
/// <see cref="Invoke{TNode}"/> is generic for the same reason
/// <see cref="JsonPathSelector.Apply{TNode}"/> is: a function must work against every JSON representation the
/// library can query, so it reaches values through the visitor on the context rather than through any
/// concrete JSON type.
/// </para>
/// <para>
/// Argument count and declared types are checked once, while the query is parsed, so an implementation may
/// rely on receiving exactly <see cref="ParameterTypes"/>.
/// </para>
/// </remarks>
public abstract class JsonPathFunction
{
    /// <summary>
    /// The name the function is called by, which must match <c>function-name = LCALPHA *(LCALPHA / "_" / DIGIT)</c>
    /// - lower-case ASCII letters, digits and underscores, starting with a letter.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>The declared type of the result, which determines where a call may appear.</summary>
    public abstract JsonPathFunctionType ReturnType { get; }

    /// <summary>The declared type of each parameter, in order.</summary>
    public abstract IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; }

    /// <summary>Applies the function to already-evaluated <paramref name="arguments"/>.</summary>
    public abstract JsonPathFunctionValue<TNode> Invoke<TNode>(
        IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
        JsonPathEvaluationContext<TNode> context);
}
