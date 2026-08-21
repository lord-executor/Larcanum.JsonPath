namespace Larcanum.JsonPath;

/// <summary>
/// Selects the value of the object member with the given <paramref name="Name"/>.
/// </summary>
public sealed record NameSelector(string Name) : JsonPathSelector
{
    public override IEnumerable<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        if (visitor.GetKind(node) == JsonPathNodeKind.Object && visitor.TryGetProperty(node, Name, out var value))
        {
            yield return value;
        }
    }
}
