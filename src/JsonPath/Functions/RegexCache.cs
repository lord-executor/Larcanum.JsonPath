using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Larcanum.JsonPath.Functions;

/// <summary>
/// The default <see cref="IRegexCache"/>.
/// </summary>
/// <remarks>
/// A pattern is not necessarily part of the query - <c>match(@.text, @.pattern)</c> takes it from the queried
/// document - so the number of distinct patterns is bounded by the data rather than by the caller. Hence the
/// hard cap: once <see cref="Capacity"/> is reached the cache simply stops growing, which keeps a hostile
/// document from turning the cache into a memory leak while still letting the handful of patterns written into
/// a query be reused.
/// <para>
/// <see cref="RegexOptions.NonBacktracking"/> is what makes this safe against catastrophic backtracking: it
/// guarantees time linear in the input length. It cannot express look-around or backreferences, which is no
/// loss because I-Regexp has neither.
/// </para>
/// </remarks>
public sealed class RegexCache : IRegexCache
{
    private readonly ConcurrentDictionary<(string Pattern, bool Anchored, long TimeoutTicks), Regex?> _cache = new();

    /// <summary>Creates a cache with the default capacity of 128 distinct patterns.</summary>
    public RegexCache()
        : this(128)
    {
    }

    /// <summary>Creates a cache that stops growing once it holds <paramref name="capacity"/> distinct patterns.</summary>
    public RegexCache(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);

        Capacity = capacity;
    }

    /// <summary>The maximum number of distinct patterns this cache holds at once.</summary>
    public int Capacity { get; }

    /// <summary>The number of patterns currently cached.</summary>
    public int Count => _cache.Count;

    /// <inheritdoc/>
    public Regex? GetOrCreate(string pattern, bool anchored, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(pattern);

        var key = (pattern, anchored, timeout.Ticks);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var compiled = Compile(pattern, anchored, timeout);

        // Racy against other threads, but only as a cap: overshooting by a few entries is harmless, whereas
        // an unbounded cache is not.
        if (_cache.Count < Capacity)
        {
            _cache.TryAdd(key, compiled);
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
