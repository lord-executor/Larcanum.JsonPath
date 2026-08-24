namespace Larcanum.JsonPath;

/// <summary>
/// Everything a segment or selector needs while a query is being evaluated: the representation adapter, the
/// options in force, and the root of the value being queried.
/// </summary>
/// <remarks>
/// The root is part of the context because a filter expression may contain an absolute query
/// (<c>$[?@.price &lt; $.limit]</c>), which is resolved against the root of the whole document rather than
/// against the node the filter is testing.
/// </remarks>
/// <typeparam name="TNode">The type used by the JSON representation to model a single value.</typeparam>
public sealed class JsonPathEvaluationContext<TNode>
{
    private readonly IJsonPathValueVisitor<TNode>? _valueVisitor;

    public JsonPathEvaluationContext(TNode root, IJsonPathVisitor<TNode> visitor, JsonPathOptions options)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        ArgumentNullException.ThrowIfNull(options);

        Root = root;
        Visitor = visitor;
        Options = options;
        _valueVisitor = visitor as IJsonPathValueVisitor<TNode>;
    }

    /// <summary>The root of the value being queried, which the root identifier <c>$</c> refers to.</summary>
    public TNode Root { get; }

    /// <summary>The adapter used to navigate the queried representation.</summary>
    public IJsonPathVisitor<TNode> Visitor { get; }

    /// <summary>The options this evaluation runs under.</summary>
    public JsonPathOptions Options { get; }

    /// <summary>Whether <see cref="Visitor"/> can read JSON values and therefore supports filter selectors.</summary>
    public bool SupportsValues => _valueVisitor is not null;

    /// <summary>
    /// The adapter used to read JSON values in filter expressions.
    /// </summary>
    /// <exception cref="NotSupportedException"><see cref="Visitor"/> does not implement <see cref="IJsonPathValueVisitor{TNode}"/>.</exception>
    public IJsonPathValueVisitor<TNode> ValueVisitor => _valueVisitor ?? throw new NotSupportedException(
        $"Evaluating a query that contains a filter selector requires a visitor implementing "
        + $"{typeof(IJsonPathValueVisitor<TNode>).Name}, but {Visitor.GetType().Name} does not implement it.");
}
