namespace Larcanum.JsonPath;

/// <summary>
/// Selects the value of the object member with the given name.
/// </summary>
public sealed class NameSelector : JsonPathSelector
{
    private readonly string _name;

    public NameSelector(string name)
    {
        _name = name;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
        if (visitor.GetKind(match.Node) == JsonPathNodeKind.Object && visitor.TryGetProperty(match.Node, _name, out var value))
        {
            yield return new JsonPathMatch<TNode>(match.Path.Append(_name), value);
        }
    }
}
