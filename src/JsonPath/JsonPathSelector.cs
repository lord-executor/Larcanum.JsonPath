namespace Larcanum.JsonPath;

/// <summary>
/// A single selector within a JSONPath segment, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3">RFC 9535 Section 2.3</see>.
/// </summary>
public abstract record JsonPathSelector;

/// <summary>
/// Selects the value of the object member with the given <paramref name="Name"/>.
/// </summary>
public sealed record NameSelector(string Name) : JsonPathSelector;

/// <summary>
/// Selects all member values of an object, or all elements of an array.
/// </summary>
public sealed record WildcardSelector : JsonPathSelector
{
    public static readonly WildcardSelector Instance = new();
}

/// <summary>
/// Selects a single array element by its zero-based <paramref name="Index"/>. Negative indices count
/// from the end of the array.
/// </summary>
public sealed record IndexSelector(int Index) : JsonPathSelector;

/// <summary>
/// Selects a range of array elements, following the same <c>start:end:step</c> semantics as Python slicing.
/// </summary>
public sealed record SliceSelector(int? Start, int? End, int Step = 1) : JsonPathSelector;
