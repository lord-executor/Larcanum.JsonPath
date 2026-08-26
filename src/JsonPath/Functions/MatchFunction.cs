namespace Larcanum.JsonPath.Functions;

/// <summary>
/// <c>match(ValueType, ValueType) -> LogicalType</c>: whether the whole string matches the pattern
/// (<see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.6">RFC 9535 Section 2.4.6</see>).
/// </summary>
public class MatchFunction : RegexFunction
{
    public override string Name => "match";

    protected override bool Anchored => true;
}
