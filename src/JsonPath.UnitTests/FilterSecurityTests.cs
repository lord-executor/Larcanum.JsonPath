using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// The defences RFC 9535 Section 4 asks for: a query must not be able to exhaust the stack, and a regular
/// expression must not be able to run away with the CPU.
/// </summary>
public class FilterSecurityTests
{
    /// <summary>
    /// The classic catastrophic-backtracking pattern against an input that does not match. A backtracking
    /// engine takes exponential time here; <see cref="System.Text.RegularExpressions.RegexOptions.NonBacktracking"/>
    /// is linear.
    /// </summary>
    /// <remarks>
    /// The timeout is set far higher than the assertion allows, so that a genuinely slow match fails this
    /// test instead of being quietly converted into a false result by the timeout.
    /// </remarks>
    [Test]
    public void Search_WithACatastrophicBacktrackingPattern_CompletesQuickly()
    {
        var options = new JsonPathOptions
        {
            AllowFilterSelectors = true,
            RegexTimeout = TimeSpan.FromSeconds(30),
        };
        var json = $$"""[{ "s": "{{new string('a', 40)}}c" }]""";
        var document = JsonSerializer.Deserialize<JsonElement>(json);
        var query = JsonPathQuery.Parse("$[?search(@.s, '(a+)+b')]", options);

        var stopwatch = Stopwatch.StartNew();
        var result = query.Evaluate(document, JsonElementVisitor.Instance);
        stopwatch.Stop();

        result.Should().BeEmpty();
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }

    [Test]
    public void Match_WithAPatternLongerThanMaxRegexLength_IsFalse()
    {
        var options = new JsonPathOptions { AllowFilterSelectors = true, MaxRegexLength = 4 };
        var document = JsonSerializer.Deserialize<JsonElement>("""[{ "s": "aaaaaaaa" }]""");

        var withinLimit = JsonPathQuery.Parse("$[?match(@.s, 'a{8}')]", options)
            .Evaluate(document, JsonElementVisitor.Instance);
        var overLimit = JsonPathQuery.Parse("$[?match(@.s, 'a{1,8}')]", options)
            .Evaluate(document, JsonElementVisitor.Instance);

        withinLimit.Should().ContainSingle();
        overLimit.Should().BeEmpty("the pattern is longer than MaxRegexLength");
    }

    [Test]
    public void Parse_DeeplyNestedParentheses_ThrowsInsteadOfExhaustingTheStack()
    {
        var path = "$[?" + new string('(', 100_000) + "@.a" + new string(')', 100_000) + "]";

        var act = () => JsonPathQuery.Parse(path, FilterTestOptions.Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Parse_DeeplyNestedFilters_ThrowsInsteadOfExhaustingTheStack()
    {
        var path = "$" + string.Concat(Enumerable.Repeat("[?@.a", 50_000)) + new string(']', 50_000);

        var act = () => JsonPathQuery.Parse(path, FilterTestOptions.Enabled);

        act.Should().Throw<JsonPathParseException>();
    }

    /// <summary>
    /// Structural equality walks two values in lockstep and must not recurse while doing so. The document is
    /// built rather than parsed because <see cref="JsonSerializer"/> caps parse depth at 64 long before this
    /// becomes interesting.
    /// </summary>
    [Test]
    public void Filter_ComparingDeeplyNestedEqualValues_DoesNotExhaustTheStack()
    {
        var document = new JsonArray(new JsonObject
        {
            ["a"] = BuildNestedArray(20_000),
            ["b"] = BuildNestedArray(20_000),
        });
        var query = JsonPathQuery.Parse("$[?@.a == @.b]", FilterTestOptions.Enabled);

        var result = query.Evaluate(document, JsonNodeVisitor.Instance);

        result.Should().ContainSingle();
    }

    [Test]
    public void Filter_ComparingDeeplyNestedDifferingValues_DoesNotExhaustTheStack()
    {
        var document = new JsonArray(new JsonObject
        {
            ["a"] = BuildNestedArray(20_000),
            ["b"] = BuildNestedArray(20_001),
        });
        var query = JsonPathQuery.Parse("$[?@.a == @.b]", FilterTestOptions.Enabled);

        var result = query.Evaluate(document, JsonNodeVisitor.Instance);

        result.Should().BeEmpty();
    }

    [Test]
    public void Evaluate_FilterWithAVisitorThatCannotReadValues_ThrowsNotSupportedException()
    {
        var query = JsonPathQuery.Parse("$[?@.a == 1]", FilterTestOptions.Enabled);

        var act = () => query.Evaluate(new StructureOnlyNode(), StructureOnlyVisitor.Instance);

        act.Should().Throw<NotSupportedException>()
            .WithMessage($"*{nameof(StructureOnlyVisitor)}*", "the message should name the visitor at fault");
    }

    [Test]
    public void Evaluate_QueryWithoutAFilterAndAVisitorThatCannotReadValues_StillWorks()
    {
        var query = JsonPathQuery.Parse("$.*");

        var act = () => query.Evaluate(new StructureOnlyNode(), StructureOnlyVisitor.Instance);

        act.Should().NotThrow("a visitor that predates filter support must keep working for every other query");
    }

    private static JsonNode BuildNestedArray(int depth)
    {
        JsonNode node = JsonValue.Create(1);
        for (var i = 0; i < depth; i++)
        {
            node = new JsonArray(node);
        }

        return node;
    }

    private sealed class StructureOnlyNode;

    /// <summary>
    /// A visitor implementing only the original <see cref="IJsonPathVisitor{TNode}"/>, standing in for one
    /// written before filter selectors existed.
    /// </summary>
    private sealed class StructureOnlyVisitor : IJsonPathVisitor<StructureOnlyNode>
    {
        public static readonly StructureOnlyVisitor Instance = new();

        public JsonPathNodeKind GetKind(StructureOnlyNode node) => JsonPathNodeKind.Object;

        public bool TryGetProperty(StructureOnlyNode node, string name, out StructureOnlyNode value)
        {
            value = node;
            return false;
        }

        public long GetArrayLength(StructureOnlyNode node) => 0L;

        public StructureOnlyNode GetArrayItem(StructureOnlyNode node, long index) => node;

        public IEnumerable<KeyValuePair<string, StructureOnlyNode>> GetObjectMembers(StructureOnlyNode node) => [];
    }
}
