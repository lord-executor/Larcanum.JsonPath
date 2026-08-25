using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// Translates and compiles I-Regexp patterns for <c>match()</c> and <c>search()</c>, keeping a bounded cache
/// of the results.
/// </summary>
/// <remarks>
/// A pattern is not necessarily part of the query - <c>match(@.text, @.pattern)</c> takes it from the queried
/// document - so the number of distinct patterns is bounded by the data rather than by the caller. Hence the
/// hard cap: once it is reached the cache simply stops growing, which keeps a hostile document from turning
/// the cache into a memory leak while still letting the handful of patterns written into a query be reused.
/// <para>
/// <see cref="RegexOptions.NonBacktracking"/> is what makes this safe against catastrophic backtracking: it
/// guarantees time linear in the input length. It cannot express look-around or backreferences, which is no
/// loss because I-Regexp has neither.
/// </para>
/// </remarks>
internal static class RegexCache
{
    private const int Capacity = 128;

    private static readonly ConcurrentDictionary<(string Pattern, bool Anchored, long TimeoutTicks), Regex?> Cache = new();

    /// <summary>
    /// Returns the compiled expression for <paramref name="pattern"/>, or <see langword="null"/> if it is not
    /// a valid I-Regexp.
    /// </summary>
    /// <param name="anchored">
    /// Whether the whole input must match, which is what separates <c>match()</c> from <c>search()</c>.
    /// </param>
    public static Regex? Get(string pattern, bool anchored, TimeSpan timeout)
    {
        var key = (pattern, anchored, timeout.Ticks);
        if (Cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var compiled = Compile(pattern, anchored, timeout);

        // Racy against other threads, but only as a cap: overshooting by a few entries is harmless, whereas
        // an unbounded cache is not.
        if (Cache.Count < Capacity)
        {
            Cache.TryAdd(key, compiled);
        }

        return compiled;
    }

    private static Regex? Compile(string pattern, bool anchored, TimeSpan timeout)
    {
        if (!InteropRegexpTranslator.TryTranslate(pattern, out var translated))
        {
            return null;
        }

        // \A and \z rather than ^ and $, because .NET's $ also matches just before a trailing newline, which
        // would make match() accept a string it should reject.
        var body = anchored ? $@"\A(?:{translated})\z" : translated;

        try
        {
            return new Regex(body, RegexOptions.NonBacktracking | RegexOptions.CultureInvariant, timeout);
        }
        catch (ArgumentException)
        {
            // The translator accepted it but .NET did not; treat it as an unusable pattern rather than
            // letting the exception escape into the middle of a query.
            return null;
        }
    }
}
