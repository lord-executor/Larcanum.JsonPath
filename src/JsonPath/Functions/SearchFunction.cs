namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>search(ValueType, ValueType) -> LogicalType</c>: whether any substring matches the pattern
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.7">RFC 9535 Section 2.4.7</see>).
/// </summary>
public class SearchFunction : RegexFunction
{
    public override string Name => "search";

    protected override bool Anchored => false;
}
