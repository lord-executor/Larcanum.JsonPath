using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

/// <summary>
/// Evaluation semantics of filter selectors, run against every JSON representation the library supports so
/// that the two visitors cannot drift apart.
/// </summary>
public abstract class FilterTestsBase<TNode>
{
    /// <summary>Objects that do and do not carry the members a comparison asks about.</summary>
    private const string PresenceJson =
        """
        [
            { "name": "neither" },
            { "name": "equal", "a": 1, "b": 1 },
            { "name": "different", "a": 1, "b": 2 },
            { "name": "nulls", "a": null, "b": null }
        ]
        """;

    protected abstract List<TNode> Query(string json, string path);

    protected abstract T Value<T>(TNode node);

    [Test]
    public void Filter_PriceBelowTen_ReturnsTheTwoCheapBooks()
    {
        // RFC 9535 Section 1.5, Table 2.
        var result = Query(BookstoreJson.Value, "$.store.book[?@.price < 10].title");

        result.Select(Value<string>).Should().Equal("Sayings of the Century", "Moby Dick");
    }

    [Test]
    public void Filter_ExistenceOfIsbn_ReturnsOnlyBooksThatHaveOne()
    {
        // RFC 9535 Section 1.5, Table 2.
        var result = Query(BookstoreJson.Value, "$..book[?@.isbn].title");

        result.Select(Value<string>).Should().Equal("Moby Dick", "The Lord of the Rings");
    }

    [Test]
    public void Filter_NegatedExistenceOfIsbn_ReturnsOnlyBooksWithout()
    {
        var result = Query(BookstoreJson.Value, "$..book[?!@.isbn].title");

        result.Select(Value<string>).Should().Equal("Sayings of the Century", "Sword of Honour");
    }

    [Test]
    public void Filter_ComparedAgainstAnAbsoluteQuery_ResolvesAgainstTheDocumentRoot()
    {
        // Every book costs less than the bicycle, which is only reachable from the root.
        var result = Query(BookstoreJson.Value, "$.store.book[?@.price < $.store.bicycle.price].title");

        result.Should().HaveCount(4);
    }

    [Test]
    public void Filter_LogicalAnd_RequiresBothOperands()
    {
        var result = Query(BookstoreJson.Value, "$..book[?@.category == 'fiction' && @.price < 10].title");

        result.Select(Value<string>).Should().Equal("Moby Dick");
    }

    [Test]
    public void Filter_LogicalOr_AcceptsEitherOperand()
    {
        var result = Query(BookstoreJson.Value, "$..book[?@.price < 9 || @.price > 20].title");

        result.Select(Value<string>).Should().Equal("Sayings of the Century", "Moby Dick", "The Lord of the Rings");
    }

    [Test]
    public void Filter_AppliedToAnObject_TestsItsMemberValues()
    {
        // The store has two members; only "bicycle" is an object carrying a price.
        var result = Query(BookstoreJson.Value, "$.store[?@.price]");

        result.Should().ContainSingle();
    }

    [Test]
    public void Filter_OverObjectMembers_SelectsTheMatchingValues()
    {
        var result = Query(BookstoreJson.Value, "$.store.bicycle[?@ > 100]");

        result.Select(Value<double>).Should().Equal(399);
    }

    /// <summary>
    /// Nothing equals Nothing, so two members that are both absent compare equal - as do two nulls. RFC 9535
    /// Section 2.3.5.2.2.
    /// </summary>
    [Test]
    public void Filter_EqualityWithAbsentMembers_TreatsNothingAsEqualToNothing()
    {
        var result = Query(PresenceJson, "$[?@.a == @.b].name");

        result.Select(Value<string>).Should().Equal("neither", "equal", "nulls");
    }

    [Test]
    public void Filter_OrderingWithAbsentMembers_YieldsFalse()
    {
        var result = Query(PresenceJson, "$[?@.a < @.b].name");

        result.Select(Value<string>).Should().Equal("different");
    }

    /// <summary>
    /// Because every ordering comparison involving Nothing is false, negating one is not the same as flipping
    /// it: <c>!(@.a &lt; 1)</c> also picks up the objects that have no <c>a</c> at all.
    /// </summary>
    [Test]
    public void Filter_NegatedOrdering_IsNotTheSameAsTheOppositeOrdering()
    {
        const string json = """[{ "id": "low", "a": 0 }, { "id": "high", "a": 5 }, { "id": "absent" }]""";

        Query(json, "$[?@.a < 1].id").Select(Value<string>).Should().Equal("low");
        Query(json, "$[?!(@.a < 1)].id").Select(Value<string>).Should().Equal("high", "absent");
        Query(json, "$[?@.a >= 1].id").Select(Value<string>).Should().Equal("high");
    }

    [Test]
    public void Filter_ComparedAgainstNull_MatchesAnExplicitNullButNotAnAbsentMember()
    {
        const string json = """[{ "id": "null", "a": null }, { "id": "absent" }]""";

        var result = Query(json, "$[?@.a == null].id");

        result.Select(Value<string>).Should().Equal("null");
    }

    [Test]
    public void Filter_ExistenceOfAnExplicitNull_IsTrueBecauseTheNodeExists()
    {
        const string json = """[{ "id": "null", "a": null }, { "id": "absent" }]""";

        var result = Query(json, "$[?@.a].id");

        result.Select(Value<string>).Should().Equal("null");
    }

    [Test]
    public void Filter_NumericEquality_ComparesByValueAndNotByType()
    {
        const string json = """[{ "id": "int", "a": 1 }, { "id": "real", "a": 1.0 }, { "id": "string", "a": "1" }]""";

        var result = Query(json, "$[?@.a == 1].id");

        result.Select(Value<string>).Should().Equal("int", "real");
    }

    [Test]
    public void Filter_EqualityOfArrays_ComparesElementwiseAndInOrder()
    {
        const string json =
            """
            [
                { "id": "same", "a": [1, 2], "b": [1, 2] },
                { "id": "reordered", "a": [1, 2], "b": [2, 1] },
                { "id": "shorter", "a": [1, 2], "b": [1] }
            ]
            """;

        var result = Query(json, "$[?@.a == @.b].id");

        result.Select(Value<string>).Should().Equal("same");
    }

    [Test]
    public void Filter_EqualityOfObjects_IgnoresMemberOrder()
    {
        const string json =
            """
            [
                { "id": "same", "a": { "x": 1, "y": 2 }, "b": { "y": 2, "x": 1 } },
                { "id": "extra", "a": { "x": 1 }, "b": { "x": 1, "y": 2 } }
            ]
            """;

        var result = Query(json, "$[?@.a == @.b].id");

        result.Select(Value<string>).Should().Equal("same");
    }

    [Test]
    public void Filter_StringComparison_OrdersLexicographically()
    {
        const string json = """[{ "s": "apple" }, { "s": "mango" }, { "s": "zebra" }]""";

        var result = Query(json, "$[?@.s < 'm'].s");

        result.Select(Value<string>).Should().Equal("apple");
    }

    [Test]
    public void Filter_BooleanComparison_MatchesTheLiteral()
    {
        const string json = """[{ "id": "yes", "f": true }, { "id": "no", "f": false }]""";

        var result = Query(json, "$[?@.f == false].id");

        result.Select(Value<string>).Should().Equal("no");
    }

    /// <summary>
    /// Ordering is only defined between two numbers or two strings; every other pairing is false rather than
    /// an error, so a mixed-type document simply yields nothing.
    /// </summary>
    [Test]
    public void Filter_OrderingBetweenIncomparableTypes_YieldsNothing()
    {
        const string json = """[{ "a": true }, { "a": null }, { "a": [1] }, { "a": { "x": 1 } }]""";

        var result = Query(json, "$[?@.a < 5]");

        result.Should().BeEmpty();
    }

    [Test]
    public void Filter_NestedFilter_IsEvaluatedAgainstTheInnerCurrentNode()
    {
        const string json =
            """
            [
                { "id": "small", "items": [{ "v": 1 }] },
                { "id": "large", "items": [{ "v": 2 }] }
            ]
            """;

        var result = Query(json, "$[?@.items[?@.v > 1]].id");

        result.Select(Value<string>).Should().Equal("large");
    }

    [Test]
    public void Filter_AppliedToAScalar_SelectsNothing()
    {
        var result = Query("""[1, "two", null, true]""", "$[*][?@]");

        result.Should().BeEmpty();
    }

    [Test]
    public void Filter_InADescendantSegment_AppliesAtEveryLevel()
    {
        var result = Query(BookstoreJson.Value, "$..[?@.price > 20]");

        result.Should().HaveCount(2, "the bicycle costs 399 and one book costs 22.99");
    }

    [Test]
    public void Filter_CurrentNodeWithoutASegment_IsAnExistenceTestOnTheChildItself()
    {
        var result = Query("""[1, 2, 3]""", "$[?@ > 1]");

        result.Select(Value<int>).Should().Equal(2, 3);
    }
}
