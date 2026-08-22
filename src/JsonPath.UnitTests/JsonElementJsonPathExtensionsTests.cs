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
