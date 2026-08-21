namespace Larcanum.JsonPath;

/// <summary>
/// Selects all member values of an object, or all elements of an array.
/// </summary>
public sealed record WildcardSelector : JsonPathSelector
{
    public static readonly WildcardSelector Instance = new();

    private WildcardSelector() { }

    public override IEnumerable<TNode> Apply<TNode>(TNode node, IJsonPathVisitor<TNode> visitor)
    {
        switch (visitor.GetKind(node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(node);
                for (var i = 0; i < length; i++)
                {
                    yield return visitor.GetArrayItem(node, i);
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(node))
                {
                    yield return member.Value;
                }

                break;
        }
    }
}
