namespace Larcanum.JsonPath;

/// <summary>
/// Selects the value of the object member with the given name.
/// </summary>
public sealed class NameSelector : JsonPathSelector
{
    /// <summary>The member name this selector looks for.</summary>
    public string Name { get; }

    public NameSelector(string name)
    {
        Name = name;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        if (visitor.GetKind(match.Node) == JsonPathNodeKind.Object && visitor.TryGetProperty(match.Node, Name, out var value))
        {
            yield return new JsonPathMatch<TNode>(match.Path.Append(Name), value);
        }
    }
}
