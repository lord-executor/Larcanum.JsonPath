using System.Text.Json.Nodes;

using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

public class JsonNodeJsonPathExtensionsTests
{
    private static JsonNode? Bookstore => JsonNode.Parse(BookstoreJson.Value);

    private static JsonNode? Letters => JsonNode.Parse("""["a","b","c","d","e","f","g"]""");

    [Test]
    public void GetAll_RootIdentifier_ReturnsTheWholeDocument()
    {
        var node = Bookstore;

        var result = node.GetAll("$").ToList();

        result.Should().ContainSingle().Which!["store"]!["bicycle"]!["color"]!.GetValue<string>().Should().Be("red");
    }

    [Test]
    public void GetAll_ChildWildcardAcrossBooks_ReturnsAllAuthorsInDocumentOrder()
    {
        var node = Bookstore;

        var result = node.GetAll("$.store.book[*].author").Select(n => n!.GetValue<string>());

        result.Should().Equal("Nigel Rees", "Evelyn Waugh", "Herman Melville", "J. R. R. Tolkien");
    }

    [Test]
    public void GetAll_DescendantMember_ReturnsAllAuthorsRegardlessOfDepth()
    {
        var node = Bookstore;

        var result = node.GetAll("$..author").Select(n => n!.GetValue<string>());

        result.Should().Equal("Nigel Rees", "Evelyn Waugh", "Herman Melville", "J. R. R. Tolkien");
    }

    [Test]
    public void GetAll_DescendantPrice_ReturnsEveryPriceInPreorderDocumentOrder()
    {
        var node = Bookstore;

        var result = node.GetAll("$.store..price").Select(n => n!.GetValue<decimal>());

        result.Should().Equal(8.95m, 12.99m, 8.99m, 22.99m, 399m);
    }

    [Test]
    public void GetAll_NegativeIndex_ReturnsTheLastBook()
    {
        var node = Bookstore;

        var result = node.GetAll("$..book[-1]").ToList();

        result.Should().ContainSingle().Which!["title"]!.GetValue<string>().Should().Be("The Lord of the Rings");
    }

    [Test]
    public void GetAll_MultipleIndices_ReturnsTheFirstTwoBooksInOrder()
    {
        var node = Bookstore;

        var result = node.GetAll("$..book[0,1]").Select(n => n!["title"]!.GetValue<string>());

        result.Should().Equal("Sayings of the Century", "Sword of Honour");
    }

    [Test]
    public void GetAll_DescendantIndexThenMissingMember_ReturnsNoMatches()
    {
        var node = Bookstore;

        var result = node.GetAll("$..book[2].publisher");

        result.Should().BeEmpty();
    }

    [Test]
    public void GetAll_DescendantWildcardFromRoot_ReturnsEveryMemberAndElementValue()
    {
        var node = Bookstore;

        var result = node.GetAll("$..*").ToList();

        result.Should().HaveCount(27);
    }

    [Test]
    public void GetAll_SliceWithNegativeStep_ReturnsElementsInReverseOrder()
    {
        var node = Letters;

        var result = node.GetAll("$[5:1:-2]").Select(n => n!.GetValue<string>());

        result.Should().Equal("f", "d");
    }

    [Test]
    public void GetAll_SliceReversingTheWholeArray_ReturnsAllElementsInReverseOrder()
    {
        var node = Letters;

        var result = node.GetAll("$[::-1]").Select(n => n!.GetValue<string>());

        result.Should().Equal("g", "f", "e", "d", "c", "b", "a");
    }

    [Test]
    public void GetAllWithPaths_DescendantMember_ReturnsTheNormalizedPathOfEveryMatch()
    {
        var node = Bookstore;

        var result = node.GetAllWithPaths("$..author").Select(m => m.Path.ToString());

        result.Should().Equal(
            "$['store']['book'][0]['author']",
            "$['store']['book'][1]['author']",
            "$['store']['book'][2]['author']",
            "$['store']['book'][3]['author']");
    }

    [Test]
    public void GetAllWithPaths_EveryNodeInTheDocument_ProducesAPathThatSelectsExactlyThatNodeAgain()
    {
        var node = Bookstore;

        var matches = node.GetAllWithPaths("$..*").ToList();

        matches.Should().NotBeEmpty();
        foreach (var match in matches)
        {
            var roundTrip = node.GetAll(match.Path.ToString()).ToList();

            roundTrip.Should().ContainSingle().Which.Should().BeSameAs(match.Node);
        }
    }

    [Test]
    public void Get_SingleMatch_ReturnsTheDeserializedValue()
    {
        var node = Bookstore;

        var price = node.Get<decimal>("$.store.bicycle.price");

        price.Should().Be(399m);
    }

    [Test]
    public void Get_NoMatches_ThrowsInvalidOperationException()
    {
        var node = Bookstore;

        var act = () => node.Get<decimal>("$.store.bicycle.weight");

        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Get_MoreThanOneMatch_ThrowsInvalidOperationException()
    {
        var node = Bookstore;

        var act = () => node.Get<string>("$..author");

        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void GetFirst_AtLeastOneMatch_ReturnsTheFirstDeserializedValue()
    {
        var node = Bookstore;

        var author = node.GetFirst<string>("$..author");

        author.Should().Be("Nigel Rees");
    }

    [Test]
    public void GetFirst_NoMatchesAndReferenceType_ReturnsNull()
    {
        var node = Bookstore;

        var result = node.GetFirst<string>("$.store.nonexistent");

        result.Should().BeNull();
    }

    [Test]
    public void GetFirst_NoMatchesAndValueType_ReturnsZero()
    {
        var node = Bookstore;

        var result = node.GetFirst<decimal>("$.store.nonexistent");

        result.Should().Be(0m);
    }

    [Test]
    public void GetWithValueType_NullValues_ReturnsDefault()
    {
        var node = new JsonObject()
        {
            ["test"] = null,
        };

        node.Get<long>("$.test").Should().Be(0L);
        node.Get<bool>("$.test").Should().Be(false);
    }

    [Test]
    public void GetWithReferenceType_NullValues_ReturnsDefault()
    {
        var node = new JsonObject()
        {
            ["test"] = null,
        };

        node.Get<string>("$.test").Should().Be(null);
    }

    [Test]
    public void ProjectBriefExample_MatchesTheDocumentedBehaviorOnJsonNode()
    {
        var json =
            """
            [
                {"foo": 42, "bar": "Hello"},
                {"foo": 666 },
                {"bar": "World", "baz": true}
            ]
            """;
        var node = JsonNode.Parse(json);

        node.Get<long>("$[0].foo").Should().Be(42);
        node.GetFirst<string>("$..bar").Should().Be("Hello");
        node.GetAll("$[0,1]").Should().HaveCount(2);
    }
}
