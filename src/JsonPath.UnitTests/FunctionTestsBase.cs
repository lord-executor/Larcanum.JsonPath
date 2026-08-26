using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// Evaluation of the five function extensions of RFC 9535 Sections 2.4.4 through 2.4.8, run against every
/// JSON representation the library supports.
/// </summary>
public abstract class FunctionTestsBase<TNode>
{
    private const string SizesJson =
        """
        [
            { "id": "string", "v": "abc" },
            { "id": "array",  "v": [1, 2, 3] },
            { "id": "object", "v": { "a": 1, "b": 2, "c": 3 } },
            { "id": "number", "v": 3 },
            { "id": "boolean", "v": true },
            { "id": "null", "v": null }
        ]
        """;

    private const string NodelistsJson =
        """
        [
            { "id": "two", "a": [7, 8] },
            { "id": "one", "a": [7] },
            { "id": "empty", "a": [] },
            { "id": "absent" }
        ]
        """;

    private const string TextsJson =
        """
        [
            { "id": "exact", "s": "abc" },
            { "id": "surrounded", "s": "xabcx" },
            { "id": "unrelated", "s": "zzz" },
            { "id": "number", "s": 42 }
        ]
        """;

    protected abstract List<TNode> Query(string json, string path);

    protected abstract T Value<T>(TNode node);

    [Test]
    public void Length_OfStringsArraysAndObjects_CountsTheirElements()
    {
        var result = Query(SizesJson, "$[?length(@.v) == 3].id");

        result.Select(Value<string>).Should().Equal("string", "array", "object");
    }

    /// <summary>
    /// A number, boolean or null has no length, and the RFC makes that Nothing rather than zero - so it
    /// compares equal to nothing at all, not even to 0.
    /// </summary>
    [Test]
    public void Length_OfAValueWithoutALength_IsNothingRatherThanZero()
    {
        Query(SizesJson, "$[?length(@.v) == 0]").Should().BeEmpty();
        Query(SizesJson, "$[?length(@.v) >= 0].id").Select(Value<string>)
            .Should().Equal("string", "array", "object");
    }

    [Test]
    public void Length_OfAnAbsentMember_IsNothing()
    {
        Query(SizesJson, "$[?length(@.missing) == 0]").Should().BeEmpty();
    }

    /// <summary>
    /// Length counts Unicode scalar values, not UTF-16 code units, so an emoji outside the BMP counts once
    /// even though .NET stores it as a surrogate pair.
    /// </summary>
    [Test]
    public void Length_OfAStringWithANonBmpCharacter_CountsScalarValues()
    {
        const string json = """[{ "id": "emoji", "s": "😀" }, { "id": "ascii", "s": "ab" }]""";

        var result = Query(json, "$[?length(@.s) == 1].id");

        result.Select(Value<string>).Should().Equal("emoji");
    }

    [Test]
    public void Count_OfANodelist_ReturnsHowManyNodesWereSelected()
    {
        var result = Query(NodelistsJson, "$[?count(@.a[*]) == 2].id");

        result.Select(Value<string>).Should().Equal("two");
    }

    /// <summary>
    /// Unlike <c>length()</c>, <c>count()</c> always produces a number, so an empty and an absent nodelist
    /// both count as zero.
    /// </summary>
    [Test]
    public void Count_OfAnEmptyOrAbsentNodelist_IsZero()
    {
        var result = Query(NodelistsJson, "$[?count(@.a[*]) == 0].id");

        result.Select(Value<string>).Should().Equal("empty", "absent");
    }

    [Test]
    public void Value_OfASingleNodeNodelist_ReturnsThatNodesValue()
    {
        var result = Query(NodelistsJson, "$[?value(@.a[*]) == 7].id");

        result.Select(Value<string>).Should().Equal("one");
    }

    [Test]
    public void Value_OfANodelistThatIsNotExactlyOneNode_IsNothing()
    {
        var result = Query(NodelistsJson, "$[?value(@.a[*]) == 7 || value(@.a[*]) == 8].id");

        result.Select(Value<string>).Should().Equal("one");
    }

    [Test]
    public void Match_RequiresThePatternToCoverTheWholeString()
    {
        var result = Query(TextsJson, "$[?match(@.s, 'abc')].id");

        result.Select(Value<string>).Should().Equal("exact");
    }

    [Test]
    public void Search_AcceptsAMatchAnywhereInTheString()
    {
        var result = Query(TextsJson, "$[?search(@.s, 'abc')].id");

        result.Select(Value<string>).Should().Equal("exact", "surrounded");
    }

    [Test]
    public void Match_WithANonStringArgument_IsFalseRatherThanAnError()
    {
        var result = Query(TextsJson, "$[?match(@.s, '42')].id");

        result.Should().BeEmpty("the value 42 is a number, not the string \"42\"");
    }

    /// <summary>
    /// I-Regexp's <c>.</c> excludes carriage return as well as line feed, where .NET's excludes only line
    /// feed - so a naive pass-through would wrongly match the carriage-return case.
    /// </summary>
    [Test]
    public void Match_Dot_ExcludesBothLineFeedAndCarriageReturn()
    {
        const string json =
            """
            [
                { "id": "linefeed", "s": "a\nb" },
                { "id": "carriagereturn", "s": "a\rb" },
                { "id": "plain", "s": "axb" }
            ]
            """;

        var result = Query(json, "$[?match(@.s, 'a.b')].id");

        result.Select(Value<string>).Should().Equal("plain");
    }

    [Test]
    public void Search_CaretAndDollar_AnchorToTheEndsOfTheString()
    {
        const string json =
            """
            [
                { "id": "start", "s": "abc" },
                { "id": "middle", "s": "xabc" },
                { "id": "trailing", "s": "abcx" }
            ]
            """;

        // "abc" and "abcx" both begin with "ab"; "abc" and "xabc" both end with "bc".
        Query(json, "$[?search(@.s, '^ab')].id").Select(Value<string>).Should().Equal("start", "trailing");
        Query(json, "$[?search(@.s, 'bc$')].id").Select(Value<string>).Should().Equal("start", "middle");
    }

    /// <summary>
    /// The end anchor is translated to <c>\z</c> rather than passed through as <c>$</c>, because .NET's
    /// <c>$</c> also matches immediately before a trailing newline - which would accept a string the pattern
    /// should reject.
    /// </summary>
    [Test]
    public void Search_EndAnchor_DoesNotMatchBeforeATrailingNewline()
    {
        const string json = """[{ "id": "clean", "s": "abc" }, { "id": "newline", "s": "abc\n" }]""";

        var result = Query(json, "$[?search(@.s, 'bc$')].id");

        result.Select(Value<string>).Should().Equal("clean");
    }

    /// <summary>
    /// <c>.</c> matches one Unicode scalar value, so it spans a whole surrogate pair rather than half of one.
    /// </summary>
    [Test]
    public void Match_Dot_MatchesASupplementaryCharacterAsOne()
    {
        const string json = """[{ "id": "supplementary", "s": "a𝄞b" }, { "id": "ascii", "s": "axb" }]""";

        var result = Query(json, "$[?match(@.s, 'a.b')].id");

        result.Select(Value<string>).Should().Equal("supplementary", "ascii");
    }

    /// <summary>
    /// Multi-character escapes are not part of I-Regexp, so a pattern using one is unusable and yields false
    /// rather than quietly behaving like a .NET regex would.
    /// </summary>
    [Test]
    [Arguments(@"\\d")]
    [Arguments(@"\\w")]
    [Arguments(@"\\s")]
    [Arguments(@"a**")]
    [Arguments(@"a*?")]
    [Arguments(@"(?=a)")]
    [Arguments(@"[a")]
    public void Match_WithAPatternOutsideTheIRegexpSubset_IsFalse(string pattern)
    {
        var result = Query(TextsJson, $"$[?match(@.s, '{pattern}')]");

        result.Should().BeEmpty();
    }

    [Test]
    public void Match_WithACharacterClassAndQuantifier_Matches()
    {
        var result = Query(TextsJson, "$[?match(@.s, '[a-c]{3}')].id");

        result.Select(Value<string>).Should().Equal("exact");
    }

    [Test]
    public void Match_WithAUnicodeCategoryEscape_Matches()
    {
        // Every all-letter string matches; only the numeric value is excluded, and that for being a number
        // rather than for its shape.
        var result = Query(TextsJson, @"$[?match(@.s, '\\p{L}+')].id");

        result.Select(Value<string>).Should().Equal("exact", "surrounded", "unrelated");
    }

    [Test]
    public void Match_WithAlternationAndGrouping_Matches()
    {
        var result = Query(TextsJson, "$[?match(@.s, '(abc)|(zzz)')].id");

        result.Select(Value<string>).Should().Equal("exact", "unrelated");
    }

    /// <summary>
    /// A pattern read out of the queried document is as valid as one written into the query, which is also
    /// why patterns are size-capped and compiled without backtracking.
    /// </summary>
    [Test]
    public void Match_WithAPatternTakenFromTheDocument_UsesThatPattern()
    {
        const string json =
            """
            [
                { "id": "matches", "s": "abc", "p": "a.c" },
                { "id": "differs", "s": "abc", "p": "z.c" }
            ]
            """;

        var result = Query(json, "$[?match(@.s, @.p)].id");

        result.Select(Value<string>).Should().Equal("matches");
    }

    [Test]
    public void Functions_ComparedAgainstEachOther_AreEvaluatedIndependently()
    {
        const string json =
            """
            [
                { "id": "same", "a": "xx", "b": [1, 2] },
                { "id": "different", "a": "x", "b": [1, 2] }
            ]
            """;

        var result = Query(json, "$[?length(@.a) == count(@.b[*])].id");

        result.Select(Value<string>).Should().Equal("same");
    }
}
