using AwesomeAssertions;

using Larcanum.JsonPath.Filters;
using Larcanum.JsonPath.Functions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// The well-typedness rules of
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.4.3">RFC 9535 Section 2.4.3</see>, which
/// are checked while the query is parsed rather than while it runs.
/// </summary>
public class FilterFunctionParserTests
{
    private static readonly JsonPathOptions Enabled = FilterTestOptions.Enabled;

    [Test]
    [Arguments("$[?length(@.a) == 3]")]
    [Arguments("$[?count(@.a[*]) == 2]")]
    [Arguments("$[?count(@..a) > 0]")]
    [Arguments("$[?value(@.a[*]) == 1]")]
    [Arguments("$[?match(@.a, 'x.*')]")]
    [Arguments("$[?search(@.a, 'x')]")]
    [Arguments("$[?!match(@.a, 'x')]")]
    [Arguments("$[?match(@.a, 'x') && @.b]")]
    [Arguments("$[?length(@.a) == length(@.b)]")]
    [Arguments("$[?count(@.a[*]) == count(@.b[*])]")]
    [Arguments("$[?length($.a) == 1]")]
    [Arguments("$[?match(@.a, $.pattern)]")]
    [Arguments("$[? count( @.a[*] ) == 2 ]")]
    public void Parse_WellTypedFunctionCall_IsAccepted(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().NotThrow();
    }

    /// <summary>
    /// A ValueType result is not a test expression: ValueType does not convert to LogicalType.
    /// </summary>
    [Test]
    [Arguments("$[?length(@.a)]")]
    [Arguments("$[?count(@.a[*])]")]
    [Arguments("$[?value(@.a[*])]")]
    public void Parse_ValueReturningFunctionAsTest_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*not a test expression*");
    }

    /// <summary>
    /// A LogicalType result cannot be compared, because LogicalType does not convert to ValueType - so the
    /// tempting <c>match(...) == true</c> has no parse.
    /// </summary>
    [Test]
    [Arguments("$[?match(@.a, 'x') == true]")]
    [Arguments("$[?search(@.a, 'x') != false]")]
    public void Parse_LogicalReturningFunctionAsComparisonOperand_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*does not return a value*");
    }

    /// <summary>
    /// A ValueType parameter only accepts a literal or a singular query; a NodesType parameter accepts any
    /// query, which is exactly the difference between <c>length()</c> and <c>count()</c>.
    /// </summary>
    [Test]
    [Arguments("$[?length(@.a[*]) == 1]")]
    [Arguments("$[?length(@..a) == 1]")]
    [Arguments("$[?match(@.a[*], 'x')]")]
    public void Parse_NonSingularQueryAsValueArgument_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*singular*");
    }

    [Test]
    public void Parse_NonSingularQueryAsNodesArgument_IsAccepted()
    {
        var act = () => JsonPathQuery.Parse("$[?count(@.a[*]) == 1]", Enabled);

        act.Should().NotThrow();
    }

    [Test]
    [Arguments("$[?length() == 1]")]
    [Arguments("$[?length(@.a, @.b) == 1]")]
    [Arguments("$[?match(@.a)]")]
    [Arguments("$[?match(@.a, 'x', 'y')]")]
    public void Parse_WrongNumberOfArguments_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*argument*");
    }

    [Test]
    [Arguments("$[?unknown(@.a)]")]
    [Arguments("$[?len(@.a) == 1]")]
    public void Parse_UnknownFunction_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*Unknown function*");
    }

    /// <summary>Function names are lower-case only, so an upper-case spelling is not the same function.</summary>
    [Test]
    [Arguments("$[?Length(@.a) == 1]")]
    [Arguments("$[?LENGTH(@.a) == 1]")]
    public void Parse_FunctionNameWithUpperCase_ThrowsJsonPathParseException(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    /// <summary>
    /// The literal keywords are spelled like function names, so the parser must only treat them as literals
    /// when no further name character follows.
    /// </summary>
    [Test]
    [Arguments("$[?true == @.a]")]
    [Arguments("$[?false == @.a]")]
    [Arguments("$[?null == @.a]")]
    public void Parse_LiteralKeywordAsComparisonOperand_IsAccepted(string path)
    {
        var act = () => JsonPathQuery.Parse(path, Enabled);

        act.Should().NotThrow();
    }

    [Test]
    public void Parse_FunctionNameStartingWithALiteralKeyword_IsTreatedAsAFunction()
    {
        // "true_ish" starts with "true" but is a function name, so this must report an unknown function
        // rather than mis-reading the leading "true" as a literal.
        var act = () => JsonPathQuery.Parse("$[?true_ish(@.a)]", Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*Unknown function*");
    }

    [Test]
    public void Parse_FunctionCall_ExposesTheResolvedFunctionOnTheAst()
    {
        var query = JsonPathQuery.Parse("$[?match(@.a, 'x')]", Enabled);

        var filter = (FilterSelector)query.Segments[0].Selectors[0];
        var call = filter.Expression.Should().BeOfType<FilterFunctionCall>().Subject;

        call.Function.Name.Should().Be("match");
        call.Function.ReturnType.Should().Be(JsonPathFunctionType.Logical);
        call.ArgumentCount.Should().Be(2);
    }
}
