namespace Larcanum.JsonPath;

/// <summary>
/// A single segment of a JSONPath query, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.5">RFC 9535 Section 2.5</see>.
/// </summary>
public abstract record JsonPathSegment(IReadOnlyList<JsonPathSelector> Selectors);

/// <summary>
/// Applies its selectors to the direct children of each input node.
/// </summary>
public sealed record ChildSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors);

/// <summary>
/// Applies its selectors to each input node and, recursively, to every descendant of that node.
/// </summary>
public sealed record DescendantSegment(IReadOnlyList<JsonPathSelector> Selectors) : JsonPathSegment(Selectors);
