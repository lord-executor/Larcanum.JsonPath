namespace Larcanum.JsonPath;

/// <summary>
/// Selects all member values of an object, or all elements of an array.
/// </summary>
public sealed class WildcardSelector : JsonPathSelector
{
    public static readonly WildcardSelector Instance = new();

    private WildcardSelector() { }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        switch (visitor.GetKind(match.Node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(match.Node);
                for (var i = 0; i < length; i++)
                {
                    yield return new JsonPathMatch<TNode>(match.Path.Append(i), visitor.GetArrayItem(match.Node, i));
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(match.Node))
                {
                    yield return new JsonPathMatch<TNode>(match.Path.Append(member.Key), member.Value);
                }

                break;
        }
    }
}
