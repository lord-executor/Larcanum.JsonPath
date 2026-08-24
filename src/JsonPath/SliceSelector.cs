namespace Larcanum.JsonPath;

/// <summary>
/// Selects a range of array elements, following the same <c>start:end:step</c> semantics as Python slicing.
/// </summary>
public sealed class SliceSelector : JsonPathSelector
{
    private readonly int? _start;
    private readonly int? _end;
    private readonly int _step;

    public SliceSelector(int? start, int? end, int step = 1)
    {
        _start = start;
        _end = end;
        _step = step;
    }

    public override IEnumerable<JsonPathMatch<TNode>> Apply<TNode>(JsonPathMatch<TNode> match, IJsonPathVisitor<TNode> visitor)
    {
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

    // The bounds/iteration algorithm defined by RFC 9535 Section 2.3.4.2.2.
    private IEnumerable<int> SliceIndices(int length)
    {
        if (_step == 0)
        {
            yield break;
        }

        var (lower, upper) = SliceBounds(_start, _end, _step, length);
        if (_step > 0)
        {
            for (var i = lower; i < upper; i += _step)
            {
                yield return i;
            }
        }
        else
        {
            for (var i = upper; i > lower; i += _step)
            {
                yield return i;
            }
        }
    }

    private static (int Lower, int Upper) SliceBounds(int? start, int? end, int step, int length)
    {
        int Normalize(int i)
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
