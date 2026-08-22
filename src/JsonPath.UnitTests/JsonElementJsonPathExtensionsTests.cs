using System.Text.Json;

using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

public class JsonElementJsonPathExtensionsTests
{
    private static JsonElement Bookstore => JsonSerializer.Deserialize<JsonElement>(BookstoreJson.Value);

    private static JsonElement Letters => JsonSerializer.Deserialize<JsonElement>("""["a","b","c","d","e","f","g"]""");

    [Test]
    public void GetAll_RootIdentifier_ReturnsTheWholeDocument()
    {
        var element = Bookstore;

        var result = element.GetAll("$").ToList();

        result.Should().ContainSingle().Which.GetProperty("store").GetProperty("bicycle").GetProperty("color").GetString().Should().Be("red");
    }

    [Test]
    public void GetAll_ChildWildcardAcrossBooks_ReturnsAllAuthorsInDocumentOrder()
    {
        var element = Bookstore;

        var result = element.GetAll("$.store.book[*].author").Select(e => e.GetString());

        result.Should().Equal("Nigel Rees", "Evelyn Waugh", "Herman Melville", "J. R. R. Tolkien");
    }

    [Test]
    public void GetAll_DescendantMember_ReturnsAllAuthorsRegardlessOfDepth()
    {
        var element = Bookstore;

        var result = element.GetAll("$..author").Select(e => e.GetString());

        result.Should().Equal("Nigel Rees", "Evelyn Waugh", "Herman Melville", "J. R. R. Tolkien");
    }

    [Test]
    public void GetAll_ChildWildcardOnObject_ReturnsEachDirectMemberValue()
    {
        var element = Bookstore;

        var result = element.GetAll("$.store.*").ToList();

        result.Should().HaveCount(2);
        result[0].ValueKind.Should().Be(JsonValueKind.Array);
        result[1].ValueKind.Should().Be(JsonValueKind.Object);
    }

    [Test]
    public void GetAll_DescendantPrice_ReturnsEveryPriceInPreorderDocumentOrder()
    {
        var element = Bookstore;

        var result = element.GetAll("$.store..price").Select(e => e.GetDecimal());

        result.Should().Equal(8.95m, 12.99m, 8.99m, 22.99m, 399m);
    }

    [Test]
    public void GetAll_DescendantThenIndex_ReturnsTheThirdBookFromEveryMatchingArray()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[2]").ToList();

        result.Should().ContainSingle().Which.GetProperty("title").GetString().Should().Be("Moby Dick");
    }

    [Test]
    public void GetAll_DescendantIndexThenMember_ReturnsTheThirdBooksAuthor()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[2].author").Select(e => e.GetString());

        result.Should().Equal("Herman Melville");
    }

    [Test]
    public void GetAll_DescendantIndexThenMissingMember_ReturnsNoMatches()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[2].publisher");

        result.Should().BeEmpty();
    }

    [Test]
    public void GetAll_NegativeIndex_ReturnsTheLastBook()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[-1]").ToList();

        result.Should().ContainSingle().Which.GetProperty("title").GetString().Should().Be("The Lord of the Rings");
    }

    [Test]
    public void GetAll_MultipleIndices_ReturnsTheFirstTwoBooksInOrder()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[0,1]").Select(e => e.GetProperty("title").GetString());

        result.Should().Equal("Sayings of the Century", "Sword of Honour");
    }

    [Test]
    public void GetAll_SliceWithOnlyEnd_ReturnsTheFirstTwoBooksInOrder()
    {
        var element = Bookstore;

        var result = element.GetAll("$..book[:2]").Select(e => e.GetProperty("title").GetString());

        result.Should().Equal("Sayings of the Century", "Sword of Honour");
    }

    [Test]
    public void GetAll_DescendantWildcardFromRoot_ReturnsEveryMemberAndElementValue()
    {
        var element = Bookstore;

        var result = element.GetAll("$..*").ToList();

        // 1 (store) + 2 (book array, bicycle object) + 4 (the four books) + 4 + 4 + 5 + 5 (book field values) + 2 (bicycle field values)
        result.Should().HaveCount(27);
        result.Should().Contain(e => e.ValueKind == JsonValueKind.String && e.GetString() == "red");
    }

    [Test]
    public void GetAll_SliceStartAndEnd_ReturnsElementsInThatRange()
    {
        var element = Letters;

        var result = element.GetAll("$[1:3]").Select(e => e.GetString());

        result.Should().Equal("b", "c");
    }

    [Test]
    public void GetAll_SliceWithOnlyStart_ReturnsFromStartToTheEnd()
    {
        var element = Letters;

        var result = element.GetAll("$[5:]").Select(e => e.GetString());

        result.Should().Equal("f", "g");
    }

    [Test]
    public void GetAll_SliceWithPositiveStep_ReturnsEveryNthElement()
    {
        var element = Letters;

        var result = element.GetAll("$[1:5:2]").Select(e => e.GetString());

        result.Should().Equal("b", "d");
    }

    [Test]
    public void GetAll_SliceWithNegativeStep_ReturnsElementsInReverseOrder()
    {
        var element = Letters;

        var result = element.GetAll("$[5:1:-2]").Select(e => e.GetString());

        result.Should().Equal("f", "d");
    }

    [Test]
    public void GetAll_SliceReversingTheWholeArray_ReturnsAllElementsInReverseOrder()
    {
        var element = Letters;

        var result = element.GetAll("$[::-1]").Select(e => e.GetString());

        result.Should().Equal("g", "f", "e", "d", "c", "b", "a");
    }

    [Test]
    public void GetAll_SliceWithZeroStep_ReturnsNoElements()
    {
        var element = Letters;

        var result = element.GetAll("$[::0]");

        result.Should().BeEmpty();
    }

    [Test]
    public void GetAllWithPaths_RootIdentifier_ReturnsTheRootPath()
    {
        var element = Bookstore;

        var result = element.GetAllWithPaths("$").ToList();

        result.Should().ContainSingle().Which.Path.ToString().Should().Be("$");
    }

    [Test]
    public void GetAllWithPaths_DescendantMember_ReturnsTheNormalizedPathOfEveryMatch()
    {
        var element = Bookstore;

        var result = element.GetAllWithPaths("$..author").Select(m => m.Path.ToString());

        result.Should().Equal(
            "$['store']['book'][0]['author']",
            "$['store']['book'][1]['author']",
            "$['store']['book'][2]['author']",
            "$['store']['book'][3]['author']");
    }

    [Test]
    public void GetAllWithPaths_AnyMatch_CarriesTheSameNodeGetAllReturns()
    {
        var element = Bookstore;

        var result = element.GetAllWithPaths("$.store..price").Select(m => m.Node.GetDecimal());

        result.Should().Equal(8.95m, 12.99m, 8.99m, 22.99m, 399m);
    }

    [Test]
    public void GetAllWithPaths_NegativeIndex_ReturnsThePathWithTheIndexCountedFromTheStart()
    {
        var element = Bookstore;

        var result = element.GetAllWithPaths("$..book[-1].title").ToList();

        result.Should().ContainSingle().Which.Path.ToString().Should().Be("$['store']['book'][3]['title']");
    }

    [Test]
    public void GetAllWithPaths_SliceWithNegativeStep_ReturnsThePathsInResultOrder()
    {
        var element = Letters;

        var result = element.GetAllWithPaths("$[5:1:-2]").Select(m => m.Path.ToString());

        result.Should().Equal("$[5]", "$[3]");
    }

    // Table 18 of RFC 9535 Section 2.7.1, for the rows that apply to an object.
    [Test]
    [Arguments("$.a", "$['a']")]
    [Arguments("$.a.b[1:2]", "$['a']['b'][1]")]
    [Arguments("$[\"\\u000B\"]", "$['\\u000b']")]
    [Arguments("$[\"\\u0061\"]", "$['a']")]
    public void GetAllWithPaths_RfcObjectExample_ReturnsTheDocumentedNormalizedPath(string path, string expected)
    {
        var element = JsonSerializer.Deserialize<JsonElement>("{\"a\": {\"b\": [10, 11, 12]}, \"\\u000B\": 1}");

        var result = element.GetAllWithPaths(path).ToList();

        result.Should().ContainSingle().Which.Path.ToString().Should().Be(expected);
    }

    // Table 18 of RFC 9535 Section 2.7.1, for the rows that apply to an array of length 5.
    [Test]
    [Arguments("$[1]", "$[1]")]
    [Arguments("$[-3]", "$[2]")]
    public void GetAllWithPaths_RfcArrayExample_ReturnsTheDocumentedNormalizedPath(string path, string expected)
    {
        var element = JsonSerializer.Deserialize<JsonElement>("[0, 1, 2, 3, 4]");

        var result = element.GetAllWithPaths(path).ToList();

        result.Should().ContainSingle().Which.Path.ToString().Should().Be(expected);
    }

    [Test]
    public void GetAllWithPaths_EveryNodeInTheDocument_ProducesAPathThatSelectsExactlyThatNodeAgain()
    {
        var element = Bookstore;

        var matches = element.GetAllWithPaths("$..*").ToList();

        matches.Should().NotBeEmpty();
        foreach (var match in matches)
        {
            var roundTrip = element.GetAll(match.Path.ToString()).ToList();

            roundTrip.Should().ContainSingle().Which.GetRawText().Should().Be(match.Node.GetRawText());
        }
    }

    [Test]
    public void GetAllWithPaths_MemberNamesRequiringEscapes_ProducesPathsThatSelectExactlyThoseMembers()
    {
        // Member names covering every branch of the normal-single-quoted rule: a name that dot notation
        // could not express, the two characters that must be escaped, the two that must not be, and a
        // control character with and without a shorthand escape.
        var element = JsonSerializer.Deserialize<JsonElement>(
            "{\"a.b\": 1, \"c d\": 2, \"e'f\": 3, \"g\\\\h\": 4, \"i\\\"j\": 5, \"k/l\": 6, \"m\\nn\": 7, \"o\\u000bp\": 8}");

        var matches = element.GetAllWithPaths("$.*").ToList();

        matches.Select(m => m.Path.ToString()).Should().Equal(
            "$['a.b']",
            "$['c d']",
            "$['e\\'f']",
            "$['g\\\\h']",
            "$['i\"j']",
            "$['k/l']",
            "$['m\\nn']",
            "$['o\\u000bp']");
        foreach (var match in matches)
        {
            element.GetAll(match.Path.ToString()).Should().ContainSingle().Which.GetInt32().Should().Be(match.Node.GetInt32());
        }
    }

    [Test]
    public void Get_SingleMatch_ReturnsTheDeserializedValue()
    {
        var element = Bookstore;

        var price = element.Get<decimal>("$.store.bicycle.price");

        price.Should().Be(399m);
    }

    [Test]
    public void Get_NoMatches_ThrowsInvalidOperationException()
    {
        var element = Bookstore;

        var act = () => element.Get<decimal>("$.store.bicycle.weight");

        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Get_MoreThanOneMatch_ThrowsInvalidOperationException()
    {
        var element = Bookstore;

        var act = () => element.Get<string>("$..author");

        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void GetFirst_AtLeastOneMatch_ReturnsTheFirstDeserializedValue()
    {
        var element = Bookstore;

        var author = element.GetFirst<string>("$..author");

        author.Should().Be("Nigel Rees");
    }

    [Test]
    public void GetFirst_NoMatchesAndReferenceType_ReturnsNull()
    {
        var element = Bookstore;

        var result = element.GetFirst<string>("$.store.nonexistent");

        result.Should().BeNull();
    }

    [Test]
    public void GetFirst_NoMatchesAndValueType_ReturnsZero()
    {
        var element = Bookstore;

        var result = element.GetFirst<decimal>("$.store.nonexistent");

        result.Should().Be(0m);
    }

    [Test]
    public void ProjectBriefExample_MatchesTheDocumentedBehavior()
    {
        var json =
            """
            [
                {"foo": 42, "bar": "Hello"},
                {"foo": 666 },
                {"bar": "World", "baz": true}
            ]
            """;
        var element = JsonSerializer.Deserialize<JsonElement>(json);

        element.Get<long>("$[0].foo").Should().Be(42);
        element.GetFirst<string>("$..bar").Should().Be("Hello");
        element.GetAll("$[0,1]").Should().HaveCount(2);
    }
}
