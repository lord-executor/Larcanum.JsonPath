namespace Larcanum.JsonPath.Filters;

/// <summary>
/// Selects those children of an array or object for which a filter expression holds, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5">RFC 9535 Section 2.3.5</see>.
/// </summary>
/// <remarks>
/// The expression is evaluated once per child, with that child as the current node <c>@</c>. Children of a
/// node that is neither an array nor an object are not selected, and neither is the node itself.
/// </remarks>
public sealed class FilterSelector : JsonPathSelector
{
    public FilterSelector(IFilterExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        Expression = expression;
    }

    public IFilterExpression Expression { get; }

    /// <inheritdoc />
    /// <remarks>Always true: a filter expression reads JSON values rather than only navigating structure.</remarks>
    public override bool RequiresValueVisitor => true;

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        switch (visitor.GetKind(match.Node))
        {
            case JsonPathNodeKind.Array:
                var length = visitor.GetArrayLength(match.Node);
                for (var i = 0; i < length; i++)
                {
                    var candidate = new JsonPathMatch<TNode>(match.Path.Append(i), visitor.GetArrayItem(match.Node, i));
                    if (Expression.Test(candidate, context))
                    {
                        yield return candidate;
                    }
                }

                break;

            case JsonPathNodeKind.Object:
                foreach (var member in visitor.GetObjectMembers(match.Node))
                {
                    var candidate = new JsonPathMatch<TNode>(match.Path.Append(member.Key), member.Value);
                    if (Expression.Test(candidate, context))
                    {
                        yield return candidate;
                    }
                }

                break;
        }
    }
}
