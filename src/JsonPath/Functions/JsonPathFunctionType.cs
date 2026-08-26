namespace Larcanum.JsonPath.Functions;

/// <summary>
/// The three declared types of the function extension type system, per
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.1">RFC 9535 Section 2.4.1</see>.
/// </summary>
public enum JsonPathFunctionType
{
    /// <summary>
    /// <c>ValueType</c>: a JSON value, or the absence of one
    /// (<see cref="JsonPathValue{TNode}.Nothing"/>).
    /// </summary>
    Value,

    /// <summary><c>LogicalType</c>: true or false. Not a JSON value, and not convertible to one.</summary>
    Logical,

    /// <summary><c>NodesType</c>: a nodelist. Converts implicitly to <see cref="Logical"/>, but never to <see cref="Value"/>.</summary>
    Nodes,
}
