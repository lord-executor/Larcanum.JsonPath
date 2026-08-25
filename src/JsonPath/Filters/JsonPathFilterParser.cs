using System.Globalization;

using Larcanum.JsonPath.Filters;
using Larcanum.JsonPath.Functions;

namespace Larcanum.JsonPath;

/// <summary>
/// The filter-expression half of the parser, covering the grammar of
/// <see href="https://datatracker.ietf.org/doc/html/rfc9535#section-2.3.5">RFC 9535 Section 2.3.5</see>.
/// </summary>
/// <remarks>
/// Unlike the segment grammar, this one is genuinely recursive - a parenthesised expression contains another
/// logical expression, and a filter query may contain another filter - so the nesting depth is capped by
/// <see cref="JsonPathOptions.MaxFilterDepth"/> to keep a crafted query from exhausting the stack
/// (RFC 9535 Section 4.1).
/// </remarks>
internal sealed partial class JsonPathParser
{
    private int _depth;

    private FilterSelector ParseFilterSelector(PathReader reader)
    {
        reader.Advance(); // consume '?'
        reader.SkipWhitespace();

        return new FilterSelector(ParseLogicalExpr(reader));
    }

    // logical-expr = logical-or-expr, and "||" binds less tightly than "&&".
    private IFilterExpression ParseLogicalExpr(PathReader reader)
    {
        EnterExpression(reader);

        var left = ParseLogicalAnd(reader);
        while (TryConsumeOperator(reader, '|'))
        {
            left = new FilterLogicalOr(left, ParseLogicalAnd(reader));
        }

        _depth--;
        return left;
    }

    private IFilterExpression ParseLogicalAnd(PathReader reader)
    {
        var left = ParseBasicExpr(reader);
        while (TryConsumeOperator(reader, '&'))
        {
            left = new FilterLogicalAnd(left, ParseBasicExpr(reader));
        }

        return left;
    }

    private IFilterExpression ParseBasicExpr(PathReader reader)
    {
        var negated = false;
        if (reader.Peek() == '!')
        {
            reader.Advance();
            reader.SkipWhitespace();
            negated = true;
        }

        // A comparable never starts with '(', so a parenthesis unambiguously opens a paren-expr.
        if (reader.Peek() == '(')
        {
            reader.Advance();
            reader.SkipWhitespace();
            var inner = ParseLogicalExpr(reader);
            reader.SkipWhitespace();
            if (reader.Peek() != ')')
            {
                throw new JsonPathParseException("Expected ')' to close a parenthesised filter expression.", reader.Position);
            }

            reader.Advance();
            return negated ? new FilterLogicalNot(inner) : inner;
        }

        var operandStart = reader.Position;
        var operand = ParseFilterOperand(reader);

        var beforeOperator = reader.Position;
        reader.SkipWhitespace();
        if (TryParseComparisonOperator(reader, out var op))
        {
            // logical-not-op attaches to paren-expr and test-expr only, so "!@.a == 1" is a syntax error.
            if (negated)
            {
                throw new JsonPathParseException(
                    "'!' cannot be applied to a comparison; wrap the comparison in parentheses instead.",
                    operandStart);
            }

            reader.SkipWhitespace();
            var rightStart = reader.Position;
            var right = AsComparable(ParseFilterOperand(reader), rightStart);

            // comparison-expr is not associative: "a == b == c" has no parse.
            var afterRight = reader.Position;
            reader.SkipWhitespace();
            if (TryParseComparisonOperator(reader, out _))
            {
                throw new JsonPathParseException("Comparison operators cannot be chained.", afterRight);
            }

            reader.Seek(afterRight);
            return new FilterComparison(AsComparable(operand, operandStart), op, right);
        }

        reader.Seek(beforeOperator);
        var test = AsTest(operand, operandStart);
        return negated ? new FilterLogicalNot(test) : test;
    }

    /// <summary>
    /// Parses whatever can stand on either side of a comparison operator, or on its own as a test. Which of
    /// the two it turned out to be is decided by the caller, since that is not known until the operator - or
    /// its absence - has been read.
    /// </summary>
    private object ParseFilterOperand(PathReader reader)
    {
        switch (reader.Peek())
        {
            case '@':
                return ParseFilterQuery(reader, isRelative: true);

            case '$':
                return ParseFilterQuery(reader, isRelative: false);

            case '"' or '\'':
                return FilterLiteral.FromString(ParseStringLiteral(reader));

            case '-' or (>= '0' and <= '9'):
                return FilterLiteral.FromNumber(ParseNumberLiteral(reader));

            // The three literal keywords are spelled like function names, so they are only keywords when not
            // followed by another name character - "true" is a literal, "truncate(...)" is a function call.
            case 't' when TryReadKeyword(reader, "true"):
                return FilterLiteral.True;

            case 'f' when TryReadKeyword(reader, "false"):
                return FilterLiteral.False;

            case 'n' when TryReadKeyword(reader, "null"):
                return FilterLiteral.Null;

            case >= 'a' and <= 'z':
                return ParseFunctionExpr(reader);

            default:
                throw new JsonPathParseException(
                    $"Unexpected character '{reader.Peek()}' in a filter expression.", reader.Position);
        }
    }

    private FilterQuery ParseFilterQuery(PathReader reader, bool isRelative)
    {
        reader.Advance(); // consume '@' or '$'

        var segments = new List<JsonPathSegment>();
        while (true)
        {
            // segments = *(S segment): blank space may precede a segment, but it must only be consumed once
            // a segment is known to follow, or "@.a == 1" would swallow the space before the operator.
            var beforeSegment = reader.Position;
            reader.SkipWhitespace();
            if (reader.Peek() is '.' or '[')
            {
                segments.Add(ParseSegment(reader));
            }
            else
            {
                reader.Seek(beforeSegment);
                break;
            }
        }

        return new FilterQuery(isRelative, segments);
    }

    /// <summary>
    /// number = (int / "-0") [ frac ] [ exp ]. Deliberately not <see cref="ParseInt"/>: <c>-0</c> is a legal
    /// number literal even though it is not a legal index.
    /// </summary>
    private static double ParseNumberLiteral(PathReader reader)
    {
        var start = reader.Position;
        if (reader.Peek() == '-')
        {
            reader.Advance();
        }

        if (!reader.IsAsciiDigit())
        {
            throw new JsonPathParseException("Expected a number.", reader.Position);
        }

        if (reader.Peek() == '0')
        {
            reader.Advance();
        }
        else
        {
            while (reader.IsAsciiDigit())
            {
                reader.Advance();
            }
        }

        if (reader.Peek() == '.')
        {
            reader.Advance();
            if (!reader.IsAsciiDigit())
            {
                throw new JsonPathParseException("Expected at least one digit after the decimal point.", reader.Position);
            }

            while (reader.IsAsciiDigit())
            {
                reader.Advance();
            }
        }

        // exp = "e" [ "-" / "+" ] 1*DIGIT, and ABNF string literals are case-insensitive unless marked
        // otherwise, so an upper-case exponent marker is equally valid.
        if (reader.Peek() is 'e' or 'E')
        {
            reader.Advance();
            if (reader.Peek() is '+' or '-')
            {
                reader.Advance();
            }

            if (!reader.IsAsciiDigit())
            {
                throw new JsonPathParseException("Expected at least one digit in the exponent.", reader.Position);
            }

            while (reader.IsAsciiDigit())
            {
                reader.Advance();
            }
        }

        var text = reader.ReadFrom(start);
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonPathParseException($"'{text}' is not a valid number.", start);
        }

        return value;
    }

    private static bool TryParseComparisonOperator(PathReader reader, out FilterComparisonOperator op)
    {
        switch (reader.Peek(), reader.Peek(1))
        {
            case ('=', '='):
                op = FilterComparisonOperator.Equal;
                break;

            case ('!', '='):
                op = FilterComparisonOperator.NotEqual;
                break;

            case ('<', '='):
                op = FilterComparisonOperator.LessThanOrEqual;
                break;

            case ('>', '='):
                op = FilterComparisonOperator.GreaterThanOrEqual;
                break;

            case ('<', _):
                op = FilterComparisonOperator.LessThan;
                reader.Advance();
                return true;

            case ('>', _):
                op = FilterComparisonOperator.GreaterThan;
                reader.Advance();
                return true;

            default:
                op = default;
                return false;
        }

        reader.Advance(2);
        return true;
    }

    // "||" and "&&" are the only two-character logical operators, and both are written as a doubled symbol.
    private static bool TryConsumeOperator(PathReader reader, char symbol)
    {
        var start = reader.Position;
        reader.SkipWhitespace();
        if (reader.Peek() == symbol && reader.Peek(1) == symbol)
        {
            reader.Advance(2);
            reader.SkipWhitespace();
            return true;
        }

        reader.Seek(start);
        return false;
    }

    private static bool TryReadKeyword(PathReader reader, string keyword)
    {
        if (!reader.StartsWith(keyword))
        {
            return false;
        }

        // function-name-char = LCALPHA / "_" / DIGIT
        if (reader.Peek(keyword.Length) is (>= 'a' and <= 'z') or '_' or (>= '0' and <= '9'))
        {
            return false;
        }

        reader.Advance(keyword.Length);
        return true;
    }

    // function-expr = function-name "(" S [function-argument *(S "," S function-argument)] S ")"
    private FilterFunctionCall ParseFunctionExpr(PathReader reader)
    {
        var nameStart = reader.Position;
        while (reader.Peek() is (>= 'a' and <= 'z') or '_' or (>= '0' and <= '9'))
        {
            reader.Advance();
        }

        var name = reader.ReadFrom(nameStart);
        if (reader.Peek() != '(')
        {
            throw new JsonPathParseException($"Expected '(' after the function name '{name}'.", reader.Position);
        }

        if (!_options.Functions.TryGet(name, out var function))
        {
            throw new JsonPathParseException($"Unknown function '{name}'.", nameStart);
        }

        reader.Advance(); // consume '('
        reader.SkipWhitespace();

        var arguments = new List<FilterFunctionArgument>();
        if (reader.Peek() != ')')
        {
            while (true)
            {
                if (arguments.Count == function.ParameterTypes.Count)
                {
                    throw new JsonPathParseException(
                        $"'{name}' takes {function.ParameterTypes.Count} argument(s), but more were given.", reader.Position);
                }

                arguments.Add(ParseFunctionArgument(reader, function, arguments.Count));
                reader.SkipWhitespace();
                if (reader.Peek() != ',')
                {
                    break;
                }

                reader.Advance();
                reader.SkipWhitespace();
            }
        }

        if (reader.Peek() != ')')
        {
            throw new JsonPathParseException("Expected ',' or ')' in a function call.", reader.Position);
        }

        reader.Advance();

        if (arguments.Count != function.ParameterTypes.Count)
        {
            throw new JsonPathParseException(
                $"'{name}' takes {function.ParameterTypes.Count} argument(s), but {arguments.Count} were given.", nameStart);
        }

        return new FilterFunctionCall(function, arguments);
    }

    /// <summary>
    /// Parses one argument against the declared type of the parameter it fills, which is where the
    /// well-typedness rules of RFC 9535 Section 2.4.3 are enforced.
    /// </summary>
    private FilterFunctionArgument ParseFunctionArgument(PathReader reader, IJsonPathFunction function, int index)
    {
        var start = reader.Position;
        switch (function.ParameterTypes[index])
        {
            // function-argument = ... / logical-expr, so a whole logical expression fits here. A function
            // returning NodesType also fits, via the implicit conversion in Section 2.4.2.
            case JsonPathFunctionType.Logical:
                return FilterFunctionArgument.ForLogical(ParseLogicalExpr(reader));

            // A NodesType parameter takes any query, singular or not - that is the whole point of count().
            case JsonPathFunctionType.Nodes:
                return ParseFilterOperand(reader) switch
                {
                    FilterQuery query => FilterFunctionArgument.ForNodes(query),
                    FilterFunctionCall { Function.ReturnType: JsonPathFunctionType.Nodes } call =>
                        FilterFunctionArgument.ForNodesFunction(call),
                    _ => throw new JsonPathParseException(
                        $"Argument {index + 1} of '{function.Name}' must be a query.", start),
                };

            default:
                return FilterFunctionArgument.ForValue(AsComparable(ParseFilterOperand(reader), start));
        }
    }

    /// <summary>
    /// Accepts an operand in comparable position. A query is only comparable when it is singular, because a
    /// nodelist of more than one node has no single value to compare (RFC 9535 Section 2.3.5.1), and a
    /// function call only when it was declared to return a value.
    /// </summary>
    private static IFilterComparable AsComparable(object operand, int position)
    {
        return operand switch
        {
            FilterQuery { IsSingular: false } => throw new JsonPathParseException(
                "Only a singular query - one built from single name and index selectors - can be compared.", position),
            FilterFunctionCall { Function.ReturnType: not JsonPathFunctionType.Value } call =>
                throw new JsonPathParseException(
                    $"'{call.Function.Name}()' does not return a value, so it cannot be compared.", position),
            IFilterComparable comparable => comparable,
            _ => throw new JsonPathParseException("This expression cannot be used as a comparison operand.", position),
        };
    }

    /// <summary>
    /// Accepts an operand standing on its own as a test-expr. Neither a literal nor a value-returning
    /// function is a test, because ValueType does not convert to LogicalType.
    /// </summary>
    private static IFilterExpression AsTest(object operand, int position)
    {
        return operand switch
        {
            FilterFunctionCall { Function.ReturnType: JsonPathFunctionType.Value } call =>
                throw new JsonPathParseException(
                    $"'{call.Function.Name}()' returns a value, which is not a test expression.", position),
            IFilterExpression expression => expression,
            _ => throw new JsonPathParseException(
                "A literal is not a test expression; compare it with something instead.", position),
        };
    }

    private void EnterExpression(PathReader reader)
    {
        if (++_depth > _options.MaxFilterDepth)
        {
            throw new JsonPathParseException(
                $"Filter expressions are nested more than {_options.MaxFilterDepth} levels deep.", reader.Position);
        }
    }
}
