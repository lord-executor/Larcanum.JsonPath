namespace Larcanum.JsonPath.Filters;

/// <summary>
/// A literal value written into a filter expression: a number, a string, <c>true</c>, <c>false</c> or
/// <c>null</c> (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.1">RFC 9535 Section 2.3.5.1</see>).
/// </summary>
/// <remarks>
/// The literal grammar has no syntax for an object or an array, so a literal is always one of the four scalar
/// JSON types or <c>null</c> - never a composite value.
/// </remarks>
public sealed class FilterLiteral : IFilterComparable
{
    private readonly JsonPathValueKind _kind;
    private readonly string? _text;
    private readonly double _number;
    private readonly bool _boolean;

    private FilterLiteral(JsonPathValueKind kind, string? text, double number, bool boolean)
    {
        _kind = kind;
        _text = text;
        _number = number;
        _boolean = boolean;
    }

    /// <summary>The literal <c>null</c>.</summary>
    public static FilterLiteral Null { get; } = new(JsonPathValueKind.Null, null, 0, false);

    /// <summary>The literal <c>true</c>.</summary>
    public static FilterLiteral True { get; } = new(JsonPathValueKind.Boolean, null, 0, true);

    /// <summary>The literal <c>false</c>.</summary>
    public static FilterLiteral False { get; } = new(JsonPathValueKind.Boolean, null, 0, false);

    public static FilterLiteral FromString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new FilterLiteral(JsonPathValueKind.String, value, 0, false);
    }

    public static FilterLiteral FromNumber(double value)
    {
        return new FilterLiteral(JsonPathValueKind.Number, null, value, false);
    }

    public JsonPathValue<TNode> Evaluate<TNode>(JsonPathMatch<TNode> current, JsonPathEvaluationContext<TNode> context)
    {
        return _kind switch
        {
            JsonPathValueKind.String => JsonPathValue<TNode>.FromString(_text!),
            JsonPathValueKind.Number => JsonPathValue<TNode>.FromNumber(_number),
            JsonPathValueKind.Boolean => JsonPathValue<TNode>.FromBoolean(_boolean),
            _ => JsonPathValue<TNode>.Null,
        };
    }
}
