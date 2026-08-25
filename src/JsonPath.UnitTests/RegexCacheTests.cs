using AwesomeAssertions;

using Larcanum.JsonPath.Functions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// <see cref="RegexCache"/>, the default <see cref="IRegexCache"/>: what it caches, what it refuses to
/// compile, and what happens once it is full.
/// </summary>
public class RegexCacheTests
{
    [Test]
    public void Constructor_NoCapacityGiven_DefaultsTo128()
    {
        var cache = new RegexCache();

        cache.Capacity.Should().Be(128);
    }

    [Test]
    public void Constructor_NegativeCapacity_ThrowsArgumentOutOfRangeException()
    {
        var act = () => new RegexCache(-1);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Get_NullPattern_ThrowsArgumentNullException()
    {
        var cache = new RegexCache();

        var act = () => cache.GetOrCreate(null!, anchored: false, TimeSpan.FromSeconds(1));

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Get_ValidPattern_ReturnsARegexThatMatchesIt()
    {
        var cache = new RegexCache();

        var regex = cache.GetOrCreate("a+", anchored: false, TimeSpan.FromSeconds(1));

        regex.Should().NotBeNull();
        regex!.IsMatch("aaa").Should().BeTrue();
    }

    /// <summary>Backreferences are not part of the I-Regexp grammar, so the translator rejects them.</summary>
    [Test]
    public void Get_PatternNotValidIRegexp_ReturnsNull()
    {
        var cache = new RegexCache();

        var regex = cache.GetOrCreate("(a)\\1", anchored: false, TimeSpan.FromSeconds(1));

        regex.Should().BeNull();
    }

    [Test]
    public void Get_SamePatternTwice_ReturnsTheCachedInstance()
    {
        var cache = new RegexCache();

        var first = cache.GetOrCreate("a+", anchored: false, TimeSpan.FromSeconds(1));
        var second = cache.GetOrCreate("a+", anchored: false, TimeSpan.FromSeconds(1));

        second.Should().BeSameAs(first);
        cache.Count.Should().Be(1);
    }

    /// <summary>
    /// <c>anchored</c> is part of the cache key, not just an input to compilation, because a pattern matched
    /// with <c>match()</c> and the same pattern matched with <c>search()</c> compile to different expressions.
    /// </summary>
    [Test]
    public void Get_SamePatternAnchoredAndUnanchored_AreCachedAndCompiledSeparately()
    {
        var cache = new RegexCache();

        var anchored = cache.GetOrCreate("a", anchored: true, TimeSpan.FromSeconds(1));
        var unanchored = cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(1));

        cache.Count.Should().Be(2);
        anchored!.IsMatch("ba").Should().BeFalse("the whole input must match when anchored");
        unanchored!.IsMatch("ba").Should().BeTrue("only a substring must match when not anchored");
    }

    [Test]
    public void Get_SamePatternWithDifferentTimeouts_AreCachedSeparately()
    {
        var cache = new RegexCache();

        cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(1));
        cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(2));

        cache.Count.Should().Be(2);
    }

    [Test]
    public void Get_DistinctPatternsUpToCapacity_CachesAllOfThem()
    {
        var cache = new RegexCache(capacity: 2);

        cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(1));
        cache.GetOrCreate("b", anchored: false, TimeSpan.FromSeconds(1));

        cache.Count.Should().Be(2);
    }

    /// <summary>
    /// Once <see cref="RegexCache.Capacity"/> is reached, a new pattern is still compiled and returned
    /// correctly - it is just not remembered, so the next lookup for it compiles it again from scratch.
    /// </summary>
    [Test]
    public void Get_PatternBeyondCapacity_IsCompiledButNotCached()
    {
        var cache = new RegexCache(capacity: 2);
        cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(1));
        cache.GetOrCreate("b", anchored: false, TimeSpan.FromSeconds(1));

        var first = cache.GetOrCreate("c", anchored: false, TimeSpan.FromSeconds(1));
        var second = cache.GetOrCreate("c", anchored: false, TimeSpan.FromSeconds(1));

        cache.Count.Should().Be(2, "the cache was already full when 'c' was first requested");
        first.Should().NotBeNull();
        second.Should().NotBeNull();
        second.Should().NotBeSameAs(first, "an uncached pattern is recompiled on every lookup");
    }

    [Test]
    public void Get_ZeroCapacity_NeverCachesAnything()
    {
        var cache = new RegexCache(capacity: 0);

        cache.GetOrCreate("a", anchored: false, TimeSpan.FromSeconds(1));

        cache.Count.Should().Be(0);
    }
}
