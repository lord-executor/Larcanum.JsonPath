using AwesomeAssertions;

using Larcanum.JsonPath.Filters;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// Parse-level behaviour of the filter grammar: what is accepted, what is rejected, and how the accepted
/// forms are structured. Evaluation semantics are covered by <see cref="FilterTestsBase{TNode}"/>.
/// </summary>
/// <remarks>
/// These tests never touch <see cref="JsonPathOptions.Default"/>. It is a mutable static, so a test that
/// assigned it would race every other test reading it while TUnit runs them in parallel.
/// </remarks>
public class FilterParserTests
{
    private static readonly JsonPathOptions Enabled = new() { AllowFilterSelectors = true };

    private static readonly JsonPathOptions Disabled = new();

    [Test]
    public void Default_OutOfTheBox_DoesNotAllowFilterSelectors()
    {
        JsonPathOptions.Default.AllowFilterSelectors.Should().BeFalse();
    }

    [Test]
    [Arguments("$[?@.foo]")]
    [Arguments("$[?@.foo == 1]")]
    [Arguments("$..book[?@.price < 10]")]
    public void Parse_FilterSelectorWhileDisabled_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Disabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*AllowFilterSelectors*");
    }

    [Test]
    [Arguments("$[?@.foo]")]
    [Arguments("$[?@.foo == 1]")]
    [Arguments("$[?@.a != 'x']")]
    [Arguments("$[?@.a <= 1 && @.b >= 2]")]
    [Arguments("$[?@.a || @.b]")]
    [Arguments("$[?!@.a]")]
    [Arguments("$[?!(@.a && @.b)]")]
    [Arguments("$[?@['a']['b'] == 1]")]
    [Arguments("$[?@ == 1]")]
    [Arguments("$[?@.a == $.b]")]
    [Arguments("$[?@..a]")]
    [Arguments("$[?@.a[*]]")]
    [Arguments("$[ ?  @.a   ==   1  ]")]
    [Arguments("$[?@.a[?@.b]]")]
    public void Parse_ValidFilterWhileEnabled_ReturnsChildSegmentWithFilterSelector(string path)
    {
        var query = JsonPathQuery.Parse(path, Enabled);

        query.Segments.Should().ContainSingle()
            .Which.Selectors.Should().ContainSingle()
            .Which.Should().BeOfType<FilterSelector>();
    }

    [Test]
    public void Parse_FilterSelector_RequiresAValueVisitor()
    {
        var query = JsonPathQuery.Parse("$[?@.a]", Enabled);

        query.Segments[0].Selectors[0].RequiresValueVisitor.Should().BeTrue();
    }

    [Test]
    public void Parse_LogicalAndBindsTighterThanOr_NestsAndInsideOr()
    {
        var query = JsonPathQuery.Parse("$[?@.a || @.b && @.c]", Enabled);

        var filter = (FilterSelector)query.Segments[0].Selectors[0];
        var or = filter.Expression.Should().BeOfType<FilterLogicalOr>().Subject;
        or.Left.Should().BeOfType<FilterQuery>();
        or.Right.Should().BeOfType<FilterLogicalAnd>();
    }

    [Test]
    public void Parse_ParenthesesOverridePrecedence_NestsOrInsideAnd()
    {
        var query = JsonPathQuery.Parse("$[?(@.a || @.b) && @.c]", Enabled);

        var filter = (FilterSelector)query.Segments[0].Selectors[0];
        var and = filter.Expression.Should().BeOfType<FilterLogicalAnd>().Subject;
        and.Left.Should().BeOfType<FilterLogicalOr>();
        and.Right.Should().BeOfType<FilterQuery>();
    }

    [Test]
    [Arguments("$[?@.a == 1]", FilterComparisonOperator.Equal)]
    [Arguments("$[?@.a != 1]", FilterComparisonOperator.NotEqual)]
    [Arguments("$[?@.a < 1]", FilterComparisonOperator.LessThan)]
    [Arguments("$[?@.a <= 1]", FilterComparisonOperator.LessThanOrEqual)]
    [Arguments("$[?@.a > 1]", FilterComparisonOperator.GreaterThan)]
    [Arguments("$[?@.a >= 1]", FilterComparisonOperator.GreaterThanOrEqual)]
    public void Parse_ComparisonOperator_ParsesTheOperator(string path, FilterComparisonOperator expected)
    {
        var query = JsonPathQuery.Parse(path, Enabled);

        var filter = (FilterSelector)query.Segments[0].Selectors[0];
        filter.Expression.Should().BeOfType<FilterComparison>().Which.Operator.Should().Be(expected);
    }

    [Test]
    [Arguments("$[?@.a == -0]")]
    [Arguments("$[?@.a == -0.5]")]
    [Arguments("$[?@.a == 1e3]")]
    [Arguments("$[?@.a == 1e-3]")]
    [Arguments("$[?@.a == 1e+3]")]
    [Arguments("$[?@.a == -1.5e-3]")]
    [Arguments("$[?@.a == 0]")]
    // ABNF string literals are case-insensitive unless marked otherwise, so "e" admits "E" too.
    [Arguments("$[?@.a == 1E2]")]
    public void Parse_NumberLiteral_IsAccepted(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().NotThrow();
    }

    /// <summary>
    /// <c>-0</c> is legal as a filter number literal but not as an index: <c>number = (int / "-0") ...</c>
    /// adds it back explicitly precisely because <c>int</c> excludes it.
    /// </summary>
    [Test]
    public void Parse_NegativeZero_IsANumberLiteralButNotAnIndex()
    {
        var asLiteral = () => JsonPathQuery.Parse("$[?@.a == -0]", Enabled);
        var asIndex = () => JsonPathQuery.Parse("$[-0]", Enabled);

        asLiteral.Should().NotThrow();
        asIndex.Should().Throw<JsonPathParseException>();
    }

    [Test]
    [Arguments("$[?@.a == 01]", "leading zeros are not allowed")]
    [Arguments("$[?@.a == 1.]", "a fraction needs at least one digit")]
    [Arguments("$[?@.a == 1e]", "an exponent needs at least one digit")]
    public void Parse_MalformedNumberLiteral_ThrowsJsonPathParseException(string path, string because)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>(because);
    }

    /// <summary>
    /// logical-not-op attaches only to paren-expr and test-expr, so it can neither negate a comparison nor
    /// stack on itself.
    /// </summary>
    [Test]
    [Arguments("$[?!@.a == 1]")]
    [Arguments("$[?!!@.a]")]
    public void Parse_NotAppliedWhereTheGrammarForbidsIt_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    /// <summary>comparison-expr is not associative, so a chain of comparisons has no parse at all.</summary>
    [Test]
    [Arguments("$[?@.a == @.b == @.c]")]
    [Arguments("$[?1 < 2 < 3]")]
    public void Parse_ChainedComparison_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*chained*");
    }

    /// <summary>
    /// Only a singular query has a single value to compare; anything that can select more than one node is
    /// rejected in comparable position rather than silently comparing an arbitrary member.
    /// </summary>
    [Test]
    [Arguments("$[?@.a[*] == 1]")]
    [Arguments("$[?@..a == 1]")]
    [Arguments("$[?@.a[0:2] == 1]")]
    [Arguments("$[?@['a','b'] == 1]")]
    [Arguments("$[?@[?@.b] == 1]")]
    public void Parse_NonSingularQueryAsComparisonOperand_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*singular*");
    }

    /// <summary>ValueType does not convert to LogicalType, so a bare literal is not a test expression.</summary>
    [Test]
    [Arguments("$[?1]")]
    [Arguments("$[?'a']")]
    [Arguments("$[?true]")]
    [Arguments("$[?null]")]
    public void Parse_LiteralAsTestExpression_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    [Arguments("$[?]")]
    [Arguments("$[?@.a &&]")]
    [Arguments("$[?@.a ||]")]
    [Arguments("$[?(@.a]")]
    [Arguments("$[?@.a)]")]
    [Arguments("$[?@.a ==]")]
    [Arguments("$[?== 1]")]
    [Arguments("$[?@.a & @.b]")]
    [Arguments("$[?@.a | @.b]")]
    public void Parse_MalformedFilterExpression_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_FilterNestedDeeperThanMaxFilterDepth_ThrowsInsteadOfExhaustingTheStack()
    {
        var options = new JsonPathOptions { AllowFilterSelectors = true, MaxFilterDepth = 8 };
        var path = "$[?" + new string('(', 32) + "@.a" + new string(')', 32) + "]";

        var act = () => JsonPathQuery.Parse(path, options);

        act.Should().Throw<JsonPathParseException>().WithMessage("*nested*");
    }

    [Test]
    public void Parse_FilterNestedWithinMaxFilterDepth_IsAccepted()
    {
        var options = new JsonPathOptions { AllowFilterSelectors = true, MaxFilterDepth = 8 };
        var path = "$[?" + new string('(', 6) + "@.a" + new string(')', 6) + "]";

        var act = () => JsonPathQuery.Parse(path, options);

        act.Should().NotThrow();
    }

    [Test]
    public void Parse_DeeplyNestedFilterWithDefaultOptions_ThrowsInsteadOfExhaustingTheStack()
    {
        var path = "$[?" + new string('(', 50_000) + "@.a" + new string(')', 50_000) + "]";

        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_FilterQuery_RecordsWhetherItIsRelativeAndSingular()
    {
        var query = JsonPathQuery.Parse("$[?@.a.b == $.c]", Enabled);

        var comparison = (FilterComparison)((FilterSelector)query.Segments[0].Selectors[0]).Expression;
        var left = comparison.Left.Should().BeOfType<FilterQuery>().Subject;
        var right = comparison.Right.Should().BeOfType<FilterQuery>().Subject;

        left.IsRelative.Should().BeTrue();
        left.IsSingular.Should().BeTrue();
        left.Segments.Should().HaveCount(2);
        right.IsRelative.Should().BeFalse();
        right.IsSingular.Should().BeTrue();
    }
}
