using System.Diagnostics.CodeAnalysis;

namespace Larcanum.JsonPath.Filters;

/// <summary>
/// An instance of the RFC 9535 declared type <c>ValueType</c>: either a JSON value or the special value
/// <see cref="Nothing"/>, which stands for the absence of a value and is distinct from every JSON value,
/// including <c>null</c> (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.1">Section 2.4.1</see>).
/// </summary>
/// <remarks>
/// A value is either a node of the queried document or a literal written in the filter expression itself.
/// Both occur on either side of a comparison (<c>@.price &lt; 10</c>), so the two are modelled by one type
/// and reduced to a common shape by <see cref="JsonPathValueComparer"/> only when they are actually compared.
/// </remarks>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
[SuppressMessage("Design", "CA1000:Do not declare static members on generic types",
    Justification = "The factory members need TNode to name the type they construct, and callers reach them "
        + "through an already-bound JsonPathValue<TNode>, so there is no inference to be lost.")]
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types",
    Justification = "Equality is defined by RFC 9535 Section 2.3.5.2.2 and depends on a visitor, so it cannot be "
        + "expressed as Equals. Offering a field-wise Equals would silently give the wrong answer.")]
public readonly struct JsonPathValue<TNode>
{
    private readonly JsonPathValueSource _source;
    private readonly JsonPathValueKind _literalKind;
    private readonly string? _text;
    private readonly double _number;
    private readonly bool _boolean;
    private readonly TNode? _node;

    private JsonPathValue(JsonPathValueSource source, JsonPathValueKind literalKind, string? text, double number, bool boolean, TNode? node)
    {
        _source = source;
        _literalKind = literalKind;
        _text = text;
        _number = number;
        _boolean = boolean;
        _node = node;
    }

    /// <summary>The absence of a value, which is what a query selecting no node yields.</summary>
    public static JsonPathValue<TNode> Nothing => default;

    /// <summary>The JSON literal <c>null</c>, which is a value and therefore not <see cref="Nothing"/>.</summary>
    public static JsonPathValue<TNode> Null { get; } =
        new(JsonPathValueSource.Literal, JsonPathValueKind.Null, null, 0, false, default);

    /// <summary>Whether this is the special value Nothing rather than a JSON value.</summary>
    public bool IsNothing => _source == JsonPathValueSource.Nothing;

    /// <summary>Wraps a node of the queried document.</summary>
    public static JsonPathValue<TNode> FromNode(TNode node)
    {
        return new JsonPathValue<TNode>(JsonPathValueSource.Node, default, null, 0, false, node);
    }

    /// <summary>Wraps a JSON string.</summary>
    public static JsonPathValue<TNode> FromString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new JsonPathValue<TNode>(JsonPathValueSource.Literal, JsonPathValueKind.String, value, 0, false, default);
    }

    /// <summary>Wraps a JSON number.</summary>
    public static JsonPathValue<TNode> FromNumber(double value)
    {
        return new JsonPathValue<TNode>(JsonPathValueSource.Literal, JsonPathValueKind.Number, null, value, false, default);
    }

    /// <summary>Wraps the JSON literal <c>true</c> or <c>false</c>.</summary>
    public static JsonPathValue<TNode> FromBoolean(bool value)
    {
        return new JsonPathValue<TNode>(JsonPathValueSource.Literal, JsonPathValueKind.Boolean, null, 0, value, default);
    }

    /// <summary>
    /// Gets the node this value wraps, if it came from the queried document rather than from a literal.
    /// </summary>
    public bool TryGetNode([MaybeNullWhen(false)] out TNode node)
    {
        node = _node!;
        return _source == JsonPathValueSource.Node;
    }

    /// <summary>
    /// Gets this value as a string, if it is one. Works uniformly for a literal and for a node of the queried
    /// document, which is why it needs the <paramref name="visitor"/>.
    /// </summary>
    public bool TryGetString(IJsonPathValueVisitor<TNode> visitor, [MaybeNullWhen(false)] out string value)
    {
        ArgumentNullException.ThrowIfNull(visitor);

        var resolved = Resolve(visitor);
        value = resolved.Text!;
        return resolved.Kind == ResolvedValueKind.String;
    }

    /// <summary>Gets this value as a number, if it is one.</summary>
    public bool TryGetNumber(IJsonPathValueVisitor<TNode> visitor, out double value)
    {
        ArgumentNullException.ThrowIfNull(visitor);

        var resolved = Resolve(visitor);
        value = resolved.Number;
        return resolved.Kind == ResolvedValueKind.Number;
    }

    /// <summary>Gets this value as a boolean, if it is one.</summary>
    public bool TryGetBoolean(IJsonPathValueVisitor<TNode> visitor, out bool value)
    {
        ArgumentNullException.ThrowIfNull(visitor);

        var resolved = Resolve(visitor);
        value = resolved.Boolean;
        return resolved.Kind == ResolvedValueKind.Boolean;
    }

    /// <summary>Whether this is the JSON literal <c>null</c>, as opposed to a value of another type or Nothing.</summary>
    public bool IsNull(IJsonPathValueVisitor<TNode> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);

        return Resolve(visitor).Kind == ResolvedValueKind.Null;
    }

    /// <summary>
    /// Reduces this value - literal or node - to the single shape the comparison rules operate on.
    /// </summary>
    internal ResolvedJsonPathValue<TNode> Resolve(IJsonPathValueVisitor<TNode> visitor)
    {
        switch (_source)
        {
            case JsonPathValueSource.Nothing:
                return ResolvedJsonPathValue<TNode>.Nothing;

            case JsonPathValueSource.Literal:
                return _literalKind switch
                {
                    JsonPathValueKind.String => ResolvedJsonPathValue<TNode>.FromString(_text!),
                    JsonPathValueKind.Number => ResolvedJsonPathValue<TNode>.FromNumber(_number),
                    JsonPathValueKind.Boolean => ResolvedJsonPathValue<TNode>.FromBoolean(_boolean),
                    _ => ResolvedJsonPathValue<TNode>.Null,
                };

            default:
                return ResolveNode(_node!, visitor);
        }
    }

    private static ResolvedJsonPathValue<TNode> ResolveNode(TNode node, IJsonPathValueVisitor<TNode> visitor)
    {
        switch (visitor.GetKind(node))
        {
            case JsonPathNodeKind.Object:
                return ResolvedJsonPathValue<TNode>.FromObject(node);

            case JsonPathNodeKind.Array:
                return ResolvedJsonPathValue<TNode>.FromArray(node);

            default:
                return visitor.GetValueKind(node) switch
                {
                    JsonPathValueKind.String => ResolvedJsonPathValue<TNode>.FromString(visitor.GetString(node)),
                    JsonPathValueKind.Number => ResolvedJsonPathValue<TNode>.FromNumber(visitor.GetNumber(node)),
                    JsonPathValueKind.Boolean => ResolvedJsonPathValue<TNode>.FromBoolean(visitor.GetBoolean(node)),
                    _ => ResolvedJsonPathValue<TNode>.Null,
                };
        }
    }

    private enum JsonPathValueSource
    {
        Nothing,
        Literal,
        Node,
    }
}
