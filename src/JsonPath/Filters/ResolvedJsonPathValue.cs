namespace Larcanum.JsonPath.Filters;

/// <summary>
/// The JSON type of a resolved value, covering both the structural kinds of <see cref="JsonPathNodeKind"/>
/// and the value kinds of <see cref="JsonPathValueKind"/>, plus the absence of a value.
/// </summary>
internal enum ResolvedValueKind
{
    Nothing,
    Null,
    Boolean,
    Number,
    String,
    Array,
    Object,
}

/// <summary>
/// A <see cref="JsonPathValue{TNode}"/> reduced to one shape, so that the comparison rules of RFC 9535
/// Section 2.3.5.2.2 can be written once instead of once per combination of literal and node operands.
/// </summary>
internal readonly struct ResolvedJsonPathValue<TNode>
{
    private ResolvedJsonPathValue(ResolvedValueKind kind, string? text, double number, bool boolean, TNode? node)
    {
        Kind = kind;
        Text = text;
        Number = number;
        Boolean = boolean;
        Node = node;
    }

    public static ResolvedJsonPathValue<TNode> Nothing => default;

    public static ResolvedJsonPathValue<TNode> Null { get; } = new(ResolvedValueKind.Null, null, 0, false, default);

    public ResolvedValueKind Kind { get; }

    public string? Text { get; }

    public double Number { get; }

    public bool Boolean { get; }

    /// <summary>The underlying node; only meaningful when <see cref="Kind"/> is Array or Object.</summary>
    public TNode? Node { get; }

    public static ResolvedJsonPathValue<TNode> FromString(string value)
    {
        return new ResolvedJsonPathValue<TNode>(ResolvedValueKind.String, value, 0, false, default);
    }

    public static ResolvedJsonPathValue<TNode> FromNumber(double value)
    {
        return new ResolvedJsonPathValue<TNode>(ResolvedValueKind.Number, null, value, false, default);
    }

    public static ResolvedJsonPathValue<TNode> FromBoolean(bool value)
    {
        return new ResolvedJsonPathValue<TNode>(ResolvedValueKind.Boolean, null, 0, value, default);
    }

    public static ResolvedJsonPathValue<TNode> FromArray(TNode node)
    {
        return new ResolvedJsonPathValue<TNode>(ResolvedValueKind.Array, null, 0, false, node);
    }

    public static ResolvedJsonPathValue<TNode> FromObject(TNode node)
    {
        return new ResolvedJsonPathValue<TNode>(ResolvedValueKind.Object, null, 0, false, node);
    }
}
