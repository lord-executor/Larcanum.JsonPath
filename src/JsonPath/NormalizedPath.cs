using System.Globalization;
using System.Text;

namespace Larcanum.JsonPath;

/// <summary>
/// The location of a node within a JSON value, expressed as a Normalized Path per
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.7">RFC 9535 Section 2.7</see>: a JSONPath
/// query in canonical bracket notation, built exclusively from single-quoted name selectors and non-negative
/// index selectors (for example <c>$['store']['book'][0]</c>). Applying a Normalized Path to the value it was
/// produced from yields exactly the node it identifies, and every node has exactly one Normalized Path.
/// </summary>
/// <remarks>
/// Instances are immutable and are built one step at a time with <see cref="Append(string)"/> and
/// <see cref="Append(long)"/>, each of which links to its parent rather than copying the path built so far.
/// That keeps appending cheap during evaluation, where a path is produced for every node that is visited but
/// only rendered for the nodes a caller actually asks about.
/// </remarks>
public sealed class NormalizedPath : IEquatable<NormalizedPath>
{
    /// <summary>The path of the root node itself: <c>$</c>.</summary>
    public static readonly NormalizedPath Root = new(null, null, 0);

    private readonly NormalizedPath? _parent;

    // A name step carries its member name here; on an index step (and on the root) it is null.
    private readonly string? _name;
    private readonly long _index;

    private string? _text;

    private NormalizedPath(NormalizedPath? parent, string? name, long index)
    {
        _parent = parent;
        _name = name;
        _index = index;
    }

    public static bool operator ==(NormalizedPath? left, NormalizedPath? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(NormalizedPath? left, NormalizedPath? right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Returns the path of the member named <paramref name="name"/> of the object identified by this path.
    /// </summary>
    public NormalizedPath Append(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new NormalizedPath(this, name, 0);
    }

    /// <summary>
    /// Returns the path of the element at <paramref name="index"/> of the array identified by this path.
    /// </summary>
    /// <param name="index">
    /// A non-negative index. A Normalized Path never uses the RFC's negative, count-from-the-end indices,
    /// so those must be resolved against the array length before they are appended.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is negative.</exception>
    public NormalizedPath Append(long index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        return new NormalizedPath(this, null, index);
    }

    /// <summary>
    /// Renders this path as a JSONPath query string, for example <c>$['a b'][2]</c>.
    /// </summary>
    public override string ToString()
    {
        // The steps are collected into a stack and rendered root-first rather than by recursing up the
        // parent chain, since the nesting depth of the queried value is not bounded (RFC 9535 Section 4.1).
        if (_text is null)
        {
            var steps = new Stack<NormalizedPath>();
            for (var step = this; step._parent is not null; step = step._parent)
            {
                steps.Push(step);
            }

            var sb = new StringBuilder("$");
            foreach (var step in steps)
            {
                step.AppendStep(sb);
            }

            _text = sb.ToString();
        }

        return _text;
    }

    public bool Equals(NormalizedPath? other)
    {
        return other is not null && (ReferenceEquals(this, other) || ToString() == other.ToString());
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as NormalizedPath);
    }

    public override int GetHashCode()
    {
        return ToString().GetHashCode(StringComparison.Ordinal);
    }

    private void AppendStep(StringBuilder sb)
    {
        sb.Append('[');
        if (_name is null)
        {
            sb.Append(_index.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            AppendQuotedName(sb, _name);
        }

        sb.Append(']');
    }

    // The normal-name-selector rule of RFC 9535 Section 2.7: single quotes, and every character escaped in
    // exactly one way so that a member name has only one possible rendering. Everything outside the cases
    // below - including the double quote and the solidus, which the general string grammar of Section 2.3.1
    // also allows to be escaped - is emitted verbatim.
    private static void AppendQuotedName(StringBuilder sb, string name)
    {
        sb.Append('\'');
        foreach (var c in name)
        {
            switch (c)
            {
                case '\b': // Backspace
                    sb.Append("\\b");
                    break;

                case '\f': // Form feed
                    sb.Append("\\f");
                    break;

                case '\n': // New line
                    sb.Append("\\n");
                    break;

                case '\r': // Carriage return
                    sb.Append("\\r");
                    break;

                case '\t': // Horizontal tab
                    sb.Append("\\t");
                    break;

                case '\'': // Single quote
                    sb.Append("\\'");
                    break;

                case '\\': // Backslash
                    sb.Append("\\\\");
                    break;

                // The control characters (0x00 - 0x1F) without a shorthand escape use the normal-hexchar rule instead,
                // which is always four hex digits with the letters in lower case.
                case < ' ':
                    sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    break;

                default:
                    sb.Append(c);
                    break;
            }
        }

        sb.Append('\'');
    }
}
