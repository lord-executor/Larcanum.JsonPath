using AwesomeAssertions;
using AwesomeAssertions.Collections;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// The tests in this class that use the <see cref="EquivalencyAssertionExtensions.BeEquivalentToRuntimeTyped"/>
/// method rely on the **public** properties of the different <see cref="JsonPathSelector"/> implementations which we
/// list here explicitly as a point of reference - if the properties are not present, then the tests will not work
/// - <see cref="NameSelector.Name"/>
/// - <see cref="IndexSelector.Index"/>
/// - <see cref="SliceSelector.Start"/>
/// - <see cref="SliceSelector.End"/>
/// - <see cref="SliceSelector.Step"/>
/// </summary>
public class JsonPathParserTests
{
    [Test]
    public void Parse_RootOnly_ReturnsQueryWithNoSegments()
    {
        var query = JsonPathQuery.Parse("$");

        query.Segments.Should().BeEmpty();
    }

    [Test]
    public void Parse_DotShorthand_ReturnsChildSegmentWithNameSelector()
    {
        var query = JsonPathQuery.Parse("$.foo");


        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new NameSelector("foo")]),
        ]);
    }

    [Test]
    public void Parse_DotShorthandChain_ReturnsOneChildSegmentPerName()
    {
        var query = JsonPathQuery.Parse("$.foo.bar");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new NameSelector("foo")]),
            new ChildSegment([new NameSelector("bar")]),
        ]);
    }

    [Test]
    public void Parse_DotWildcard_ReturnsChildSegmentWithWildcardSelector()
    {
        var query = JsonPathQuery.Parse("$.*");

        query.Segments.Should().HaveCount(1)
            .And.Subject.Single().Should().BeOfType<ChildSegment>()
            .Which.Selectors.Should().HaveCount(1)
            .And.Subject.Single().Should().BeSameAs(WildcardSelector.Instance);
    }

    [Test]
    [Arguments("$[\"foo\"]")]
    [Arguments("$['foo']")]
    public void Parse_BracketNameSelector_ReturnsChildSegmentWithNameSelector(string path)
    {
        var query = JsonPathQuery.Parse(path);

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new NameSelector("foo")]),
        ]);
    }

    [Test]
    public void Parse_NameSelectorWithEscapeSequences_DecodesEscapes()
    {
        var query = JsonPathQuery.Parse(@"$['a\nb\tc']");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new NameSelector("a\nb\tc")]),
        ]);
    }

    [Test]
    public void Parse_NameSelectorWithUnicodeEscape_DecodesCodePoint()
    {
        var query = JsonPathQuery.Parse(@"$['é']");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new NameSelector("é")]),
        ]);
    }

    [Test]
    public void Parse_BracketWildcard_ReturnsChildSegmentWithWildcardSelector()
    {
        var query = JsonPathQuery.Parse("$[*]");

        query.Segments.Should().HaveCount(1)
            .And.Subject.Single().Should().BeOfType<ChildSegment>()
            .Which.Selectors.Should().HaveCount(1)
            .And.Subject.Single().Should().BeSameAs(WildcardSelector.Instance);
    }

    [Test]
    [Arguments("$[0]", 0)]
    [Arguments("$[-1]", -1)]
    [Arguments("$[42]", 42)]
    public void Parse_IndexSelector_ReturnsChildSegmentWithIndexSelector(string path, int expectedIndex)
    {
        var query = JsonPathQuery.Parse(path);

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new IndexSelector(expectedIndex)]),
        ]);
    }

    [Test]
    public void Parse_SliceSelectorWithAllParts_ParsesStartEndStep()
    {
        var query = JsonPathQuery.Parse("$[1:5:2]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new SliceSelector(1, 5, 2)]),
        ]);
    }

    [Test]
    public void Parse_SliceSelectorWithoutStep_DefaultsStepToOne()
    {
        var query = JsonPathQuery.Parse("$[1:3]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new SliceSelector(1, 3, 1)]),
        ]);
    }

    [Test]
    public void Parse_SliceSelectorWithAllPartsOmitted_ReturnsNullBoundsAndDefaultStep()
    {
        var query = JsonPathQuery.Parse("$[:]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new SliceSelector(null, null, 1)]),
        ]);
    }

    [Test]
    public void Parse_SliceSelectorWithNegativeStepOnly_ParsesStep()
    {
        var query = JsonPathQuery.Parse("$[::-1]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new SliceSelector(null, null, -1)]),
        ]);
    }

    [Test]
    public void Parse_MultipleSelectors_ReturnsAllSelectorsInOrder()
    {
        var query = JsonPathQuery.Parse("$[0,'a',2:4]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment(
            [
                new IndexSelector(0),
                new NameSelector("a"),
                new SliceSelector(2, 4, 1),
            ]),
        ]);
    }

    [Test]
    public void Parse_WhitespaceInsideBracketedSelection_IsIgnored()
    {
        var query = JsonPathQuery.Parse("$[ 0 , 1 ]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new ChildSegment([new IndexSelector(0), new IndexSelector(1)]),
        ]);
    }

    [Test]
    public void Parse_DescendantDotShorthand_ReturnsDescendantSegmentWithNameSelector()
    {
        var query = JsonPathQuery.Parse("$..foo");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new DescendantSegment([new NameSelector("foo")]),
        ]);
    }

    [Test]
    public void Parse_DescendantWildcard_ReturnsDescendantSegmentWithWildcardSelector()
    {
        var query = JsonPathQuery.Parse("$..*");

        query.Segments.Should().HaveCount(1)
            .And.Subject.Single().Should().BeOfType<DescendantSegment>()
            .Which.Selectors.Should().HaveCount(1)
            .And.Subject.Single().Should().BeSameAs(WildcardSelector.Instance);
    }

    [Test]
    public void Parse_DescendantBracketedSelection_ReturnsDescendantSegmentWithSelectors()
    {
        var query = JsonPathQuery.Parse("$..[0]");

        query.Segments.Should().BeEquivalentToRuntimeTyped(
        [
            new DescendantSegment([new IndexSelector(0)]),
        ]);
    }

    [Test]
    [Arguments("")]
    [Arguments("foo")]
    [Arguments(".foo")]
    public void Parse_QueryNotStartingWithRootIdentifier_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    [Arguments("$[?@.foo]")]
    [Arguments("$[?@.foo == 1]")]
    public void Parse_FilterSelector_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_UnterminatedStringLiteral_ThrowsJsonPathParseException()
    {
        var act = () => JsonPathQuery.Parse("$['foo");

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_UnclosedBracket_ThrowsJsonPathParseException()
    {
        var act = () => JsonPathQuery.Parse("$[0");

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    [Arguments("$[01]")]
    [Arguments("$[-0]")]
    public void Parse_NonCanonicalInteger_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_InvalidEscapeSequence_ThrowsJsonPathParseException()
    {
        var act = () => JsonPathQuery.Parse(@"$['\x']");

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_UnexpectedCharacterAfterWhitespace_ThrowsJsonPathParseException()
    {
        var act = () => JsonPathQuery.Parse("$ foo");

        act.Should().Throw<JsonPathParseException>();
    }
}
