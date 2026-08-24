using AwesomeAssertions;

namespace Larcanum.JsonPath.UnitTests;

public abstract class MovieTestsBase<TNode>
{
    protected abstract IJsonPathVisitor<TNode> Visitor { get; }

    [Test]
    public void Query_RootOnly_ReturnsMoviesArray()
    {
        var result = Query(JsonPathQuery.Parse("$"));

        result.Should().HaveCount(1);
        IsArray(result.Single()).Should().BeTrue();
        ArrayLength(result.Single()).Should().Be(10);
    }

    [Test]
    public void Query_ChildWithId_ReturnsEmptySet()
    {
        var result = Query(JsonPathQuery.Parse("$.id"));

        result.Should().HaveCount(0);
    }

    [Test]
    public void Query_DescendantWithId_ReturnsAllMovies()
    {
        var result = Query(JsonPathQuery.Parse("$..id"));

        result.Should().HaveCount(10);
        result.Select(Value<int>).Should().Equal(Enumerable.Range(1, 10));
    }

    [Test]
    [Arguments("$", "[50]")]
    [Arguments("$.*", "['director']")]
    [Arguments("$..actors", ".salary")]
    [Arguments("$[2:6]..actors", "[3]")]
    public void Query_Nonexisting_ReturnsEmptyResult(string baseQuery, string lastSegment)
    {
        var baseResult = Query(JsonPathQuery.Parse(baseQuery));
        var finalResult = Query(JsonPathQuery.Parse(baseQuery + lastSegment));

        baseResult.Should().HaveCountGreaterThan(0);
        finalResult.Should().HaveCount(0);
    }

    [Test]
    [Arguments("$.*.actors.*.actor_id")]
    [Arguments("$.[*].actors.[*].actor_id")]
    [Arguments("$.[*]['actors'][*]['actor_id']")]
    [Arguments("$.[:]['actors'].[:].['actor_id']")]
    [Arguments("$..actor_id")]
    [Arguments("$.*.actors..actor_id")]
    [Arguments("$.*.actors..[\"actor_id\"]")]
    public void Query_AllActorsWithActorId_ReturnsAllActorIds(string query)
    {
        var result = Query(JsonPathQuery.Parse(query));

        result.Should().HaveCount(22);
        result.Select(Value<int>).Distinct().Order().Should().Equal(Enumerable.Range(101, 16));
    }

    [Test]
    [Arguments(0, "The Godfather")]
    [Arguments(2, "Inception")]
    [Arguments(-3, "Saving Private Ryan")]
    [Arguments(-1, "Pulp Fiction")]
    public void Query_IndexSelector_ReturnsExpectedMovie(int index, string expectedTitle)
    {
        var result = Query(JsonPathQuery.Parse($"$.[{index}].title"));

        result.Should().HaveCount(1);
        Value<string>(result.Single()).Should().Be(expectedTitle);
    }

    [Test]
    public void Query_WildcardOnArray_ReturnsAllArrayItems()
    {
        // Oppenheimer
        var result = Query(JsonPathQuery.Parse("$[4].genre.*"));

        result.Should().HaveCount(3);
        result.Select(Value<string>).Should().Equal([
            "Biography",
            "Drama",
            "History"
        ]);
    }

    [Test]
    public void Query_WildcardOnObject_ReturnsPropertyValues()
    {
        // The Avengers
        var result = Query(JsonPathQuery.Parse("$[1].actors[1].*"));

        result.Should().HaveCount(3);
        Value<int>(result[0]).Should().Be(104);
        Value<string>(result[1]).Should().Be("Scarlett Johansson");
        Value<string>(result[2]).Should().Be("Natasha Romanoff / Black Widow");
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(5)]
    [Arguments(7)]
    public void Query_SliceWithStep_ReturnsEveryNth(int stepSize)
    {
        // The Avengers
        var result = Query(JsonPathQuery.Parse($"$[::{stepSize}].id"));

        var expected = Enumerable.Range(0, 10)
            .Where(x => x % stepSize == 0)
            .Select(x => x + 1)
            .ToList();

        result.Should().HaveCount(expected.Count);
        result.Select(Value<int>).Should().Equal(expected);
    }

    [Test]
    [Arguments(-1)]
    [Arguments(-2)]
    [Arguments(-3)]
    [Arguments(-5)]
    [Arguments(-7)]
    public void Query_SliceWithNegativeStep_ReturnsEveryNth(int stepSize)
    {
        // The Avengers
        var result = Query(JsonPathQuery.Parse($"$[::{stepSize}].id"));

        var expected = Enumerable.Range(0, 10)
            .Where(x => x % stepSize == 0)
            .Select(x => 10 - x)
            .ToList();

        result.Should().HaveCount(expected.Count);
        result.Select(Value<int>).Should().Equal(expected);
    }

    [Test]
    [Arguments("$[3:7].id")]
    [Arguments("$[3:7:1].id")]
    [Arguments("$[3:-3:1].id")]
    public void Query_SliceMiddle_ReturnsMiddleFour(string query)
    {
        // The Avengers
        var result = Query(JsonPathQuery.Parse(query));

        result.Should().HaveCount(4);
        result.Select(Value<int>).Should().Equal([4, 5, 6, 7]);
    }

    [Test]
    public void Query_SliceMoviesExtractActors_Returns()
    {
        // The Avengers
        var result = Query(JsonPathQuery.Parse("$[-2:-9:-3]..name"));

        result.Select(Value<string>).Should().Equal([
            // Forrest Gump
            "Tom Hanks",
            "Robin Wright",
            // The Dark Knight Rises
            "Christian Bale",
            "Anne Hathaway",
            "Cillian Murphy",
            // Inception
            "Leonardo DiCaprio",
            "Cillian Murphy"
        ]);
    }

    protected abstract List<TNode> Query(JsonPathQuery query);

    protected abstract T Value<T>(TNode node);

    private bool IsArray(TNode node)
    {
        return Visitor.GetKind(node) == JsonPathNodeKind.Array;
    }

    private long ArrayLength(TNode node)
    {
        return Visitor.GetArrayLength(node);
    }
}
