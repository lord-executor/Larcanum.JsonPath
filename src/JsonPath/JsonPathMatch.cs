namespace Larcanum.JsonPath;

/// <summary>
/// A single node of a JSONPath nodelist, together with the <see cref="NormalizedPath"/> that identifies where
/// in the queried value that node was found.
/// </summary>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
public readonly record struct JsonPathMatch<TNode>(NormalizedPath Path, TNode Node);
