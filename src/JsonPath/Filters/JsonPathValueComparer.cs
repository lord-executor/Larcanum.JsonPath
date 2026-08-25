namespace Larcanum.JsonPath.Filters;

/// <summary>
/// The comparison rules for filter expressions, as defined by
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5.2.2">RFC 9535 Section 2.3.5.2.2</see>.
/// </summary>
/// <remarks>
/// Only <c>==</c> and <c>&lt;</c> are primitive; the RFC derives the other four operators from them, and so
/// does <see cref="Compare{TNode}"/>. That derivation is not the familiar one: because every ordering
/// comparison involving Nothing yields false, <c>!(a &lt; b)</c> is not equivalent to <c>a &gt;= b</c>.
/// </remarks>
internal static class JsonPathValueComparer
{
    public static bool Compare<TNode>(
        FilterComparisonOperator op,
        JsonPathValue<TNode> left,
        JsonPathValue<TNode> right,
        IJsonPathValueVisitor<TNode> visitor)
    {
        return op switch
        {
            FilterComparisonOperator.Equal => Equal(left, right, visitor),
            FilterComparisonOperator.NotEqual => !Equal(left, right, visitor),
            FilterComparisonOperator.LessThan => LessThan(left, right, visitor),
            FilterComparisonOperator.LessThanOrEqual => LessThan(left, right, visitor) || Equal(left, right, visitor),
            FilterComparisonOperator.GreaterThan => LessThan(right, left, visitor),
            _ => LessThan(right, left, visitor) || Equal(left, right, visitor),
        };
    }

    public static bool Equal<TNode>(JsonPathValue<TNode> left, JsonPathValue<TNode> right, IJsonPathValueVisitor<TNode> visitor)
    {
        return ValuesEqual(left.Resolve(visitor), right.Resolve(visitor), visitor);
    }

    /// <summary>
    /// Only two numbers or two strings are ever ordered; every other pairing - including any involving
    /// Nothing - yields false.
    /// </summary>
    public static bool LessThan<TNode>(JsonPathValue<TNode> left, JsonPathValue<TNode> right, IJsonPathValueVisitor<TNode> visitor)
    {
        var resolvedLeft = left.Resolve(visitor);
        var resolvedRight = right.Resolve(visitor);

        return (resolvedLeft.Kind, resolvedRight.Kind) switch
        {
            (ResolvedValueKind.Number, ResolvedValueKind.Number) => resolvedLeft.Number < resolvedRight.Number,
            (ResolvedValueKind.String, ResolvedValueKind.String) => CompareByCodePoint(resolvedLeft.Text!, resolvedRight.Text!) < 0,
            _ => false,
        };
    }

    private static bool ValuesEqual<TNode>(
        ResolvedJsonPathValue<TNode> left,
        ResolvedJsonPathValue<TNode> right,
        IJsonPathValueVisitor<TNode> visitor)
    {
        if (left.Kind != right.Kind)
        {
            return false;
        }

        return left.Kind switch
        {
            // Nothing equals Nothing and nothing else; null equals null.
            ResolvedValueKind.Nothing or ResolvedValueKind.Null => true,
            ResolvedValueKind.Boolean => left.Boolean == right.Boolean,
            ResolvedValueKind.Number => left.Number == right.Number,
            ResolvedValueKind.String => string.Equals(left.Text, right.Text, StringComparison.Ordinal),
            _ => DeepEqual(left.Node!, right.Node!, visitor),
        };
    }

    /// <summary>
    /// Structural equality of two arrays or two objects. Uses an explicit stack rather than recursion because
    /// the nesting depth of the compared values is not bounded (RFC 9535 Section 4.1).
    /// </summary>
    private static bool DeepEqual<TNode>(TNode leftRoot, TNode rightRoot, IJsonPathValueVisitor<TNode> visitor)
    {
        var pending = new Stack<(TNode Left, TNode Right)>();
        pending.Push((leftRoot, rightRoot));

        while (pending.TryPop(out var pair))
        {
            var left = JsonPathValue<TNode>.FromNode(pair.Left).Resolve(visitor);
            var right = JsonPathValue<TNode>.FromNode(pair.Right).Resolve(visitor);
            if (left.Kind != right.Kind)
            {
                return false;
            }

            switch (left.Kind)
            {
                case ResolvedValueKind.Boolean:
                    if (left.Boolean != right.Boolean)
                    {
                        return false;
                    }

                    break;

                case ResolvedValueKind.Number:
                    if (left.Number != right.Number)
                    {
                        return false;
                    }

                    break;

                case ResolvedValueKind.String:
                    if (!string.Equals(left.Text, right.Text, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    break;

                case ResolvedValueKind.Array:
                    if (!PushArrayItems(pair.Left, pair.Right, visitor, pending))
                    {
                        return false;
                    }

                    break;

                case ResolvedValueKind.Object:
                    if (!PushObjectMembers(pair.Left, pair.Right, visitor, pending))
                    {
                        return false;
                    }

                    break;

                default:
                    // Null and Nothing carry nothing further to compare.
                    break;
            }
        }

        return true;
    }

    private static bool PushArrayItems<TNode>(
        TNode left,
        TNode right,
        IJsonPathValueVisitor<TNode> visitor,
        Stack<(TNode Left, TNode Right)> pending)
    {
        var length = visitor.GetArrayLength(left);
        if (length != visitor.GetArrayLength(right))
        {
            return false;
        }

        for (var i = 0; i < length; i++)
        {
            pending.Push((visitor.GetArrayItem(left, i), visitor.GetArrayItem(right, i)));
        }

        return true;
    }

    // Two objects are equal when they have the same member names and equal values per name. Member order is
    // not part of the comparison because it is not part of the JSON data model.
    private static bool PushObjectMembers<TNode>(
        TNode left,
        TNode right,
        IJsonPathValueVisitor<TNode> visitor,
        Stack<(TNode Left, TNode Right)> pending)
    {
        var rightMembers = new Dictionary<string, TNode>(StringComparer.Ordinal);
        foreach (var member in visitor.GetObjectMembers(right))
        {
            rightMembers[member.Key] = member.Value;
        }

        var leftCount = 0;
        foreach (var member in visitor.GetObjectMembers(left))
        {
            if (!rightMembers.TryGetValue(member.Key, out var counterpart))
            {
                return false;
            }

            pending.Push((member.Value, counterpart));
            leftCount++;
        }

        return leftCount == rightMembers.Count;
    }

    /// <summary>
    /// Orders two strings by Unicode code point. <see cref="string.CompareOrdinal(string,string)"/> compares
    /// UTF-16 code units instead, which sorts a surrogate pair (U+10000 and above) before U+E000..U+FFFF
    /// rather than after it.
    /// </summary>
    private static int CompareByCodePoint(string left, string right)
    {
        var leftRunes = left.EnumerateRunes();
        var rightRunes = right.EnumerateRunes();

        while (true)
        {
            var hasLeft = leftRunes.MoveNext();
            var hasRight = rightRunes.MoveNext();
            if (!hasLeft)
            {
                return hasRight ? -1 : 0;
            }

            if (!hasRight)
            {
                return 1;
            }

            var comparison = leftRunes.Current.Value.CompareTo(rightRunes.Current.Value);
            if (comparison != 0)
            {
                return comparison;
            }
        }
    }
}
