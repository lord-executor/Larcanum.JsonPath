using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests.Compliance;

/// <summary>
/// Runs the official
/// <see href="https://github.com/jsonpath-standard/jsonpath-compliance-test-suite">JSONPath Compliance Test
/// Suite</see>, the shared conformance suite most RFC 9535 implementations are measured against.
/// </summary>
/// <remarks>
/// The cases are reported in aggregate rather than one test per case: a single failure list naming every
/// case is far easier to act on than several hundred individual results, and it makes the set of known
/// deviations explicit in one place.
/// </remarks>
public class ComplianceTests
{
    private static readonly JsonPathOptions Options = new() { AllowFilterSelectors = true };

    private static readonly JsonSerializerOptions CaseOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private static readonly Lazy<List<ComplianceTestCase>> Cases = new(Load);

    /// <summary>
    /// Cases this implementation knowingly does not pass, each with the reason. Every entry is a documented
    /// limitation in <c>README.md</c> rather than a silently skipped test.
    /// </summary>
    private static readonly Dictionary<string, string> KnownDeviations = new(StringComparer.Ordinal);

    [Test]
    public void ComplianceSuite_ValidSelectors_SelectTheExpectedNodes()
    {
        var failures = new List<string>();

        foreach (var testCase in Cases.Value.Where(c => !c.InvalidSelector))
        {
            if (KnownDeviations.ContainsKey(testCase.Name))
            {
                continue;
            }

            try
            {
                var actual = JsonPathQuery.Parse(testCase.Selector, Options)
                    .Evaluate(testCase.Document, JsonElementVisitor.Instance)
                    .Select(Canonicalize)
                    .ToList();

                if (!MatchesAnyExpectation(testCase.Result, testCase.Results, actual, out var expected))
                {
                    failures.Add($"{testCase.Name}\n    selector: {testCase.Selector}"
                        + $"\n    expected: {expected}\n    actual:   [{string.Join(", ", actual)}]");
                }
            }
            catch (Exception ex) when (ex is JsonPathParseException or NotSupportedException or InvalidOperationException)
            {
                failures.Add($"{testCase.Name}\n    selector: {testCase.Selector}\n    threw: {ex.Message}");
            }
        }

        failures.Should().BeEmpty(BuildReport(failures, "valid selectors"));
    }

    [Test]
    public void ComplianceSuite_InvalidSelectors_AreRejected()
    {
        var failures = new List<string>();

        foreach (var testCase in Cases.Value.Where(c => c.InvalidSelector))
        {
            if (KnownDeviations.ContainsKey(testCase.Name))
            {
                continue;
            }

            try
            {
                JsonPathQuery.Parse(testCase.Selector, Options);
                failures.Add($"{testCase.Name}\n    selector: {testCase.Selector}\n    was accepted but must be rejected");
            }
            catch (JsonPathParseException)
            {
                // Expected.
            }
        }

        failures.Should().BeEmpty(BuildReport(failures, "invalid selectors"));
    }

    [Test]
    public void ComplianceSuite_ValidSelectors_ProduceTheExpectedNormalizedPaths()
    {
        var failures = new List<string>();

        // The nine non-deterministic cases carry results_paths instead of result_paths, so both have to be
        // admitted or those cases would go unchecked.
        foreach (var testCase in Cases.Value.Where(c => !c.InvalidSelector && (c.ResultPaths ?? c.ResultsPaths) is not null))
        {
            if (KnownDeviations.ContainsKey(testCase.Name))
            {
                continue;
            }

            try
            {
                var actual = JsonPathQuery.Parse(testCase.Selector, Options)
                    .EvaluateWithPaths(testCase.Document, JsonElementVisitor.Instance)
                    .Select(match => match.Path.ToString())
                    .ToList();

                if (!MatchesAnyPathExpectation(testCase, actual, out var expected))
                {
                    failures.Add($"{testCase.Name}\n    selector: {testCase.Selector}"
                        + $"\n    expected: {expected}\n    actual:   [{string.Join(", ", actual)}]");
                }
            }
            catch (Exception ex) when (ex is JsonPathParseException or NotSupportedException or InvalidOperationException)
            {
                failures.Add($"{testCase.Name}\n    selector: {testCase.Selector}\n    threw: {ex.Message}");
            }
        }

        failures.Should().BeEmpty(BuildReport(failures, "normalized paths"));
    }

    [Test]
    public void KnownDeviations_OnlyNameCasesThatActuallyExist()
    {
        var names = Cases.Value.Select(c => c.Name).ToHashSet(StringComparer.Ordinal);

        KnownDeviations.Keys.Should().OnlyContain(name => names.Contains(name));
    }

    [Test]
    public void ComplianceSuite_IsLoaded()
    {
        Cases.Value.Should().HaveCountGreaterThan(500);
    }

    private static bool MatchesAnyExpectation(
        JsonElement? result,
        JsonElement? results,
        List<string> actual,
        out string expected)
    {
        if (result is { } single)
        {
            var nodes = single.EnumerateArray().Select(Canonicalize).ToList();
            expected = $"[{string.Join(", ", nodes)}]";
            return nodes.SequenceEqual(actual, StringComparer.Ordinal);
        }

        // A handful of cases are non-deterministic because object member order is not defined; any of the
        // listed nodelists is a correct answer.
        var alternatives = results!.Value.EnumerateArray()
            .Select(alternative => alternative.EnumerateArray().Select(Canonicalize).ToList())
            .ToList();

        expected = "one of " + string.Join(" | ", alternatives.Select(a => $"[{string.Join(", ", a)}]"));
        return alternatives.Any(alternative => alternative.SequenceEqual(actual, StringComparer.Ordinal));
    }

    private static bool MatchesAnyPathExpectation(ComplianceTestCase testCase, List<string> actual, out string expected)
    {
        if (testCase.ResultsPaths is { } alternatives)
        {
            var options = alternatives.EnumerateArray()
                .Select(alternative => alternative.EnumerateArray().Select(p => p.GetString()!).ToList())
                .ToList();

            expected = "one of " + string.Join(" | ", options.Select(a => $"[{string.Join(", ", a)}]"));
            return options.Any(option => option.SequenceEqual(actual, StringComparer.Ordinal));
        }

        var paths = testCase.ResultPaths!.Value.EnumerateArray().Select(p => p.GetString()!).ToList();
        expected = $"[{string.Join(", ", paths)}]";
        return paths.SequenceEqual(actual, StringComparer.Ordinal);
    }

    /// <summary>
    /// Renders a node to a stable JSON string so that expected and actual can be compared as text without
    /// the original document's formatting getting in the way.
    /// </summary>
    private static string Canonicalize(JsonElement element)
    {
        return JsonSerializer.Serialize(element);
    }

    private static string BuildReport(List<string> failures, string what)
    {
        if (failures.Count == 0)
        {
            return string.Empty;
        }

        var report = new StringBuilder();
        report.Append(CultureInfo.InvariantCulture, $"{failures.Count} compliance {what} case(s) failed:\n");
        foreach (var failure in failures)
        {
            report.Append("  - ").Append(failure).Append('\n');
        }

        return report.ToString();
    }

    private static List<ComplianceTestCase> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Compliance", "cts.json");
        using var stream = File.OpenRead(path);
        var suite = JsonSerializer.Deserialize<ComplianceSuite>(stream, CaseOptions)!;

        return suite.Tests;
    }

    private sealed class ComplianceSuite
    {
        public List<ComplianceTestCase> Tests { get; set; } = [];
    }

    private sealed class ComplianceTestCase
    {
        public string Name { get; set; } = string.Empty;

        public string Selector { get; set; } = string.Empty;

        public JsonElement Document { get; set; }

        public JsonElement? Result { get; set; }

        public JsonElement? Results { get; set; }

        [JsonPropertyName("result_paths")]
        public JsonElement? ResultPaths { get; set; }

        [JsonPropertyName("results_paths")]
        public JsonElement? ResultsPaths { get; set; }

        [JsonPropertyName("invalid_selector")]
        public bool InvalidSelector { get; set; }

        public List<string>? Tags { get; set; }
    }
}
