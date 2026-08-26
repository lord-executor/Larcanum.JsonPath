namespace Larcanum.JsonPath.Filters;

/// <summary>
/// The six comparison operators of the filter grammar, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.1">RFC 9535 Section 2.3.5.1</see>.
/// </summary>
public enum FilterComparisonOperator
{
    /// <summary><c>==</c></summary>
    Equal,

    /// <summary><c>!=</c></summary>
    NotEqual,

    /// <summary><c>&lt;</c></summary>
    LessThan,

    /// <summary><c>&lt;=</c></summary>
    LessThanOrEqual,

    /// <summary><c>&gt;</c></summary>
    GreaterThan,

    /// <summary><c>&gt;=</c></summary>
    GreaterThanOrEqual,
}
