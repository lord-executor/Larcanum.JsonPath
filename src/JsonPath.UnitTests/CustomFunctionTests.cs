using System.Text.Json;

using AwesomeAssertions;

using Larcanum.JsonPath.Filters;
using Larcanum.JsonPath.Functions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// The function extension point: registering functions of each declared type and calling them from a query,
/// using only the public API a consumer of the package would have.
/// </summary>
public class CustomFunctionTests
{
    private const string Json =
        """
        [
            { "id": "two", "n": 2, "a": [1, 2] },
            { "id": "three", "n": 3, "a": [1, 2, 3] }
        ]
        """;

    private static readonly JsonPathOptions Options = new()
    {
        AllowFilterSelectors = true,
        Functions = JsonPathFunctionRegistry.Default.With(new IsEvenFunction(), new DoubledFunction(), new FirstFunction()),
    };

    [Test]
    public void CustomLogicalFunction_UsedAsATest_FiltersOnItsResult()
    {
        var result = Query("$[?is_even(@.n)].id");

        result.Should().Equal("two");
    }

    [Test]
    public void CustomValueFunction_UsedInAComparison_ComparesItsResult()
    {
        var result = Query("$[?doubled(@.n) == 6].id");

        result.Should().Equal("three");
    }

    [Test]
    public void CustomNodesFunction_ReceivesTheWholeNodelist()
    {
        var result = Query("$[?first(@.a[*]) == 1].id");

        result.Should().Equal("two", "three");
    }

    [Test]
    public void CustomFunction_ComposedWithABuiltIn_Works()
    {
        var result = Query("$[?doubled(length(@.a)) == 6].id");

        result.Should().Equal("three");
    }

    [Test]
    public void CustomFunction_UsedInTheWrongPosition_IsRejectedLikeABuiltIn()
    {
        var asTest = () => JsonPathQuery.Parse("$[?doubled(@.n)]", Options);
        var asComparable = () => JsonPathQuery.Parse("$[?is_even(@.n) == true]", Options);

        asTest.Should().Throw<JsonPathParseException>();
        asComparable.Should().Throw<JsonPathParseException>();
    }

    [Test]
    public void Registry_WithoutTheCustomFunction_RejectsTheCall()
    {
        var act = () => JsonPathQuery.Parse("$[?is_even(@.n)]", FilterTestOptions.Enabled);

        act.Should().Throw<JsonPathParseException>().WithMessage("*Unknown function*");
    }

    /// <summary>
    /// <see cref="JsonPathFunctionRegistry.With"/> returns a new registry, so a registry already handed to
    /// options cannot gain functions behind that query's back.
    /// </summary>
    [Test]
    public void With_DoesNotModifyTheRegistryItWasCalledOn()
    {
        var extended = JsonPathFunctionRegistry.Default.With(new IsEvenFunction());

        JsonPathFunctionRegistry.Default.TryGet("is_even", out _).Should().BeFalse();
        extended.TryGet("is_even", out _).Should().BeTrue();
    }

    [Test]
    public void Default_HoldsExactlyTheFiveFunctionsFromTheRfc()
    {
        JsonPathFunctionRegistry.Default.Names.Should().BeEquivalentTo("length", "count", "match", "search", "value");
    }

    [Test]
    [Arguments("Upper")]
    [Arguments("_leading")]
    [Arguments("9leading")]
    [Arguments("has-dash")]
    public void Registry_WithAnInvalidFunctionName_ThrowsArgumentException(string name)
    {
        var act = () => new JsonPathFunctionRegistry([new NamedFunction(name)]);

        act.Should().Throw<ArgumentException>();
    }

    private static List<string> Query(string path)
    {
        var document = JsonSerializer.Deserialize<JsonElement>(Json);

        return JsonPathQuery.Parse(path, Options)
            .Evaluate(document, JsonElementVisitor.Instance)
            .Select(node => node.GetString()!)
            .ToList();
    }

    /// <summary>A LogicalType function, usable wherever a test expression is.</summary>
    private sealed class IsEvenFunction : JsonPathFunction
    {
        public override string Name => "is_even";

        public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Logical;

        public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Value];

        public override JsonPathFunctionValue<TNode> Invoke<TNode>(
            IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
            JsonPathEvaluationContext<TNode> context)
        {
            var isEven = arguments[0].AsValue().TryGetNumber(context.ValueVisitor, out var number)
                && number % 2 == 0;

            return JsonPathFunctionValue<TNode>.FromLogical(isEven);
        }
    }

    /// <summary>A ValueType function, usable on either side of a comparison.</summary>
    private sealed class DoubledFunction : JsonPathFunction
    {
        public override string Name => "doubled";

        public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Value;

        public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Value];

        public override JsonPathFunctionValue<TNode> Invoke<TNode>(
            IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
            JsonPathEvaluationContext<TNode> context)
        {
            return arguments[0].AsValue().TryGetNumber(context.ValueVisitor, out var number)
                ? JsonPathFunctionValue<TNode>.FromNumber(number * 2)
                : JsonPathFunctionValue<TNode>.Nothing;
        }
    }

    /// <summary>A NodesType parameter, which accepts a non-singular query the way <c>count()</c> does.</summary>
    private sealed class FirstFunction : JsonPathFunction
    {
        public override string Name => "first";

        public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Value;

        public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [JsonPathFunctionType.Nodes];

        public override JsonPathFunctionValue<TNode> Invoke<TNode>(
            IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
            JsonPathEvaluationContext<TNode> context)
        {
            var nodes = arguments[0].AsNodes();

            return nodes.Count > 0
                ? JsonPathFunctionValue<TNode>.FromValue(JsonPathValue<TNode>.FromNode(nodes[0].Node))
                : JsonPathFunctionValue<TNode>.Nothing;
        }
    }

    private sealed class NamedFunction : JsonPathFunction
    {
        public NamedFunction(string name)
        {
            Name = name;
        }

        public override string Name { get; }

        public override JsonPathFunctionType ReturnType => JsonPathFunctionType.Logical;

        public override IReadOnlyList<JsonPathFunctionType> ParameterTypes { get; } = [];

        public override JsonPathFunctionValue<TNode> Invoke<TNode>(
            IReadOnlyList<JsonPathFunctionValue<TNode>> arguments,
            JsonPathEvaluationContext<TNode> context)
        {
            return JsonPathFunctionValue<TNode>.FromLogical(true);
        }
    }
}
