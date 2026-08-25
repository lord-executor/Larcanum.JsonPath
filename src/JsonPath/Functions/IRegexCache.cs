using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// Compiles and caches the I-Regexp patterns used by <c>match()</c> and <c>search()</c>.
/// </summary>
/// <remarks>
/// A pattern is not necessarily part of the query - <c>match(@.text, @.pattern)</c> takes it from the queried
/// document - so implementations should bound how much they cache rather than growing without limit.
/// Attach a custom implementation through <see cref="JsonPathOptions.RegexCache"/>, for example to scope the
/// cache per tenant in a long-running service, or to swap in a no-op cache for a test.
/// </remarks>
public interface IRegexCache
{
    /// <summary>
    /// Returns the compiled expression for <paramref name="pattern"/>, or <see langword="null"/> if it is not
    /// a valid I-Regexp.
    /// </summary>
    /// <param name="anchored">
    /// Whether the whole input must match, which is what separates <c>match()</c> from <c>search()</c>.
    /// </param>
    /// <param name="timeout">The timeout the compiled expression is given, part of the cache key.</param>
    Regex? GetOrCreate(string pattern, bool anchored, TimeSpan timeout);
}
