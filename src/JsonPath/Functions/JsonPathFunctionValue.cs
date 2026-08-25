using System.Diagnostics.CodeAnalysis;

using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// A value flowing into or out of a function extension: one of the three declared types of
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.1">RFC 9535 Section 2.4.1</see>.
/// </summary>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
[SuppressMessage("Design", "CA1000:Do not declare static members on generic types",
    Justification = "The factory members need TNode to name the type they construct, and callers reach them "
        + "through an already-bound JsonPathFunctionValue<TNode>, so there is no inference to be lost.")]
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types",
    Justification = "Equality of the wrapped JSON values is defined by RFC 9535 Section 2.3.5.2.2 and needs a "
        + "visitor, so a field-wise Equals would silently give the wrong answer.")]
public readonly struct JsonPathFunctionValue<TNode>
{
    private readonly JsonPathValue<TNode> _value;
    private readonly bool _logical;
    private readonly IReadOnlyList<JsonPathMatch<TNode>>? _nodes;

    private JsonPathFunctionValue(
        JsonPathFunctionType type,
        JsonPathValue<TNode> value,
        bool logical,
        IReadOnlyList<JsonPathMatch<TNode>>? nodes)
    {
        Type = type;
        _value = value;
        _logical = logical;
        _nodes = nodes;
    }

    /// <summary>The declared type of this value.</summary>
    public JsonPathFunctionType Type { get; }

    /// <summary>A <c>ValueType</c> holding the absence of a value.</summary>
    public static JsonPathFunctionValue<TNode> Nothing => default;

    /// <summary>Wraps a JSON value or Nothing as a <c>ValueType</c>.</summary>
    public static JsonPathFunctionValue<TNode> FromValue(JsonPathValue<TNode> value)
    {
        return new JsonPathFunctionValue<TNode>(JsonPathFunctionType.Value, value, false, null);
    }

    /// <summary>Wraps a JSON number as a <c>ValueType</c>.</summary>
    public static JsonPathFunctionValue<TNode> FromNumber(double value)
    {
        return FromValue(JsonPathValue<TNode>.FromNumber(value));
    }

    /// <summary>Wraps a truth value as a <c>LogicalType</c>.</summary>
    public static JsonPathFunctionValue<TNode> FromLogical(bool value)
    {
        return new JsonPathFunctionValue<TNode>(JsonPathFunctionType.Logical, default, value, null);
    }

    /// <summary>Wraps a nodelist as a <c>NodesType</c>.</summary>
    public static JsonPathFunctionValue<TNode> FromNodes(IReadOnlyList<JsonPathMatch<TNode>> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        return new JsonPathFunctionValue<TNode>(JsonPathFunctionType.Nodes, default, false, nodes);
    }

    /// <summary>
    /// Reads this as a <c>ValueType</c>. There is no conversion into <c>ValueType</c>, so anything else
    /// yields Nothing - a case the parser's well-typedness check already rules out.
    /// </summary>
    public JsonPathValue<TNode> AsValue()
    {
        return Type == JsonPathFunctionType.Value ? _value : JsonPathValue<TNode>.Nothing;
    }

    /// <summary>
    /// Reads this as a <c>LogicalType</c>, applying the one implicit conversion the RFC defines: a nodelist
    /// is true exactly when it is not empty (Section 2.4.2).
    /// </summary>
    public bool AsLogical()
    {
        return Type switch
        {
            JsonPathFunctionType.Logical => _logical,
            JsonPathFunctionType.Nodes => _nodes!.Count > 0,
            _ => false,
        };
    }

    /// <summary>Reads this as a <c>NodesType</c>, yielding an empty nodelist for anything else.</summary>
    public IReadOnlyList<JsonPathMatch<TNode>> AsNodes()
    {
        return Type == JsonPathFunctionType.Nodes ? _nodes! : [];
    }
}
