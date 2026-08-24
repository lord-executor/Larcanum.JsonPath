namespace Larcanum.JsonPath;

/// <summary>
/// Selects a range of array elements, following the same <c>start:end:step</c> semantics as Python slicing.
/// </summary>
public sealed class SliceSelector : JsonPathSelector
{
    /// <summary>The first index of the slice, or <see langword="null"/> if the query omitted it.</summary>
    public long? Start { get; }

    /// <summary>The index the slice stops before, or <see langword="null"/> if the query omitted it.</summary>
    public long? End { get; }

    /// <summary>The distance between selected indices; defaults to 1 and may be negative.</summary>
    public long Step { get; }

    public SliceSelector(long? start, long? end, long step = 1)
    {
        Start = start;
        End = end;
        Step = step;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, JsonPathEvaluationContext<TNode> context)
    {
        var visitor = context.Visitor;
        if (visitor.GetKind(match.Node) != JsonPathNodeKind.Array)
        {
            yield break;
        }

        var length = visitor.GetArrayLength(match.Node);
        foreach (var i in SliceIndices(length))
        {
            yield return new JsonPathMatch<TNode>(match.Path.Append(i), visitor.GetArrayItem(match.Node, i));
        }
    }

    // The bounds/iteration algorithm defined by RFC 9535 Section 2.3.4.2.2. The running index is 64-bit.
    private IEnumerable<long> SliceIndices(long length)
    {
        if (Step == 0)
        {
            yield break;
        }

        var (lower, upper) = SliceBounds(Start, End, Step, length);
        if (Step > 0)
        {
            for (var i = lower; i < upper; i += Step)
            {
                yield return i;
            }
        }
        else
        {
            for (var i = upper; i > lower; i += Step)
            {
                yield return i;
            }
        }
    }

    private static (long Lower, long Upper) SliceBounds(long? start, long? end, long step, long length)
    {
        long Normalize(long i)
        {
            return i < 0 ? length + i : i;
        }

        if (step >= 0)
        {
            var lower = start is { } s ? Math.Clamp(Normalize(s), 0, length) : 0;
            var upper = end is { } e ? Math.Clamp(Normalize(e), 0, length) : length;
            return (lower, upper);
        }
        else
        {
            var upper = start is { } s ? Math.Clamp(Normalize(s), -1, length - 1) : length - 1;
            var lower = end is { } e ? Math.Clamp(Normalize(e), -1, length - 1) : -1;
            return (lower, upper);
        }
    }
}
