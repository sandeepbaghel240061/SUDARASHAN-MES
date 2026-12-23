using System.Globalization;
using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

/// <summary>A formula that is not valid, or cannot be calculated with the current values.</summary>
public sealed class FormulaException(string message) : Exception(message);

/// <summary>
/// A parsed formula. Formulas are used as conditions of action groups and to calculate the values written to
/// machine points. A formula is a small expression language: numbers, 'text', true and false, point references
/// <c>{Connection\Group\Point}</c> with an optional property (<c>.Value</c> (default), <c>.Number</c>,
/// <c>.Quality</c>, <c>.Previous</c>, <c>.TimeStamp</c>, <c>.Alias</c>, <c>.IsGood</c>), the operators
/// <c>+ - * / %  == != &lt; &gt; &lt;= &gt;=  &amp;&amp; || !</c>, brackets, and the functions Abs, Min, Max, Round,
/// Floor, Ceiling, Len, Upper, Lower, Trim, Contains, StartsWith, EndsWith, Iif, Number, Text and IsNull.
/// Formulas only read point values; they cannot call code, read files or change anything.
/// </summary>
public sealed class Formula
{
    private readonly FormulaNode _root;

    private Formula(string text, FormulaNode root, IReadOnlyList<string> pointAliases)
    {
        Text = text;
        _root = root;
        PointAliases = pointAliases;
    }

    public string Text { get; }

    /// <summary>Aliases of all points the formula refers to.</summary>
    public IReadOnlyList<string> PointAliases { get; }

    /// <summary>Parses a formula. Throws <see cref="FormulaException"/> with the position of the first mistake.</summary>
    public static Formula Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormulaException("The formula is empty.");
        }
        var parser = new FormulaParser(text);
        var root = parser.ParseAll();
        return new Formula(text, root, parser.PointAliases);
    }

    /// <summary>The point node when the whole formula is one point reference; otherwise null.</summary>
    internal PointNode? AsSinglePoint()
    {
        return _root as PointNode;
    }

    /// <summary>Calculates the formula. The result is a decimal, a bool, a string or null.</summary>
    public object? Evaluate(IPointReadings readings)
    {
        return _root.Evaluate(readings);
    }

    /// <summary>Calculates a formula that must give true or false. Numbers other than zero count as true.</summary>
    public bool EvaluateCondition(IPointReadings readings)
    {
        var result = Evaluate(readings);
        return result switch
        {
            bool booleanResult => booleanResult,
            decimal numberResult => numberResult != 0m,
            null => false,
            _ => throw new FormulaException(
                $"The condition gave the text '{result}'. A condition must give true or false."),
        };
    }

    /// <summary>The result as text, the way it is written to a point (numbers without trailing zeros).</summary>
    public string EvaluateToText(IPointReadings readings)
    {
        return FormulaValue.ToText(Evaluate(readings));
    }
}

internal static class FormulaValue
{
    public static string ToText(object? value)
    {
        return value switch
        {
            null => string.Empty,
            bool booleanValue => booleanValue ? "true" : "false",
            decimal numberValue => SignalProcessing.FormatNumber(numberValue),
            _ => value.ToString() ?? string.Empty,
        };
    }

    public static decimal ToNumber(object? value, string what)
    {
        switch (value)
        {
            case decimal numberValue:
                return numberValue;
            case bool booleanValue:
                return booleanValue ? 1m : 0m;
            case string textValue:
                var parsed = SignalProcessing.ParseNumber(textValue);
                if (parsed is { } parsedNumber)
                {
                    return parsedNumber;
                }
                throw new FormulaException($"{what}: '{textValue}' is not a number.");
            default:
                throw new FormulaException($"{what}: there is no value.");
        }
    }

    public static bool ToBoolean(object? value, string what)
    {
        switch (value)
        {
            case bool booleanValue:
                return booleanValue;
            case decimal numberValue:
                return numberValue != 0m;
            case string textValue:
                if (string.Equals(textValue, "true", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (string.Equals(textValue, "false", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                throw new FormulaException($"{what}: '{textValue}' is not true or false.");
            default:
                throw new FormulaException($"{what}: there is no value.");
        }
    }

    public static bool AreEqual(object? left, object? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }
        if (left is bool || right is bool)
        {
            return ToBoolean(left, "Comparison") == ToBoolean(right, "Comparison");
        }
        if (left is decimal || right is decimal)
        {
            var leftNumber = TryNumber(left);
            var rightNumber = TryNumber(right);
            if (leftNumber is not null && rightNumber is not null)
            {
                return leftNumber == rightNumber;
            }
            return false;
        }
        return string.Equals(left.ToString(), right.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static decimal? TryNumber(object value)
    {
        return value switch
        {
            decimal numberValue => numberValue,
            string textValue => SignalProcessing.ParseNumber(textValue),
            _ => null,
        };
    }
}

// ---- syntax tree -------------------------------------------------------------------------------

internal abstract class FormulaNode
{
    public abstract object? Evaluate(IPointReadings readings);
}

internal sealed class LiteralNode(object? value) : FormulaNode
{
    public override object? Evaluate(IPointReadings readings) => value;
}

internal enum PointProperty
{
    Value,
    Number,
    Quality,
    Previous,
    TimeStamp,
    Alias,
    IsGood,
}

internal sealed class PointNode(string alias, PointProperty property) : FormulaNode
{
    public override object? Evaluate(IPointReadings readings)
    {
        if (!readings.TryGet(alias, out var reading))
        {
            throw new FormulaException($"Point {alias} is not available to this formula.");
        }
        switch (property)
        {
            case PointProperty.Alias:
                return reading.Alias;
            case PointProperty.Quality:
                return reading.Quality.ToString();
            case PointProperty.IsGood:
                return reading.Quality == TagQuality.Good;
            case PointProperty.TimeStamp:
                if (reading.TimestampUtc is { } timestamp)
                {
                    return timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
                }
                return null;
            case PointProperty.Previous:
                return Typed(reading, reading.PreviousValue);
            case PointProperty.Number:
                return FormulaValue.ToNumber(reading.Value, $"Point {alias}");
            default:
                return Typed(reading, reading.Value);
        }
    }

    private static object? Typed(PointReading reading, string? text)
    {
        if (text is null)
        {
            return null;
        }
        switch (reading.DataType)
        {
            case TagDataType.Boolean:
                return SignalProcessing.IsTrue(text);
            case TagDataType.String:
                return text;
            default:
                var number = SignalProcessing.ParseNumber(text);
                if (number is { } parsedNumber)
                {
                    return parsedNumber;
                }
                return text;
        }
    }
}

internal sealed class UnaryNode(string operatorText, FormulaNode operand) : FormulaNode
{
    public override object? Evaluate(IPointReadings readings)
    {
        var value = operand.Evaluate(readings);
        if (operatorText == "!")
        {
            return !FormulaValue.ToBoolean(value, "Operator !");
        }
        return -FormulaValue.ToNumber(value, "Operator -");
    }
}

internal sealed class BinaryNode(string operatorText, FormulaNode left, FormulaNode right) : FormulaNode
{
    public override object? Evaluate(IPointReadings readings)
    {
        // && and || stop as soon as the answer is known, so "A != 0 && B / A > 1" never divides by zero.
        if (operatorText == "&&")
        {
            if (!FormulaValue.ToBoolean(left.Evaluate(readings), "Operator &&"))
            {
                return false;
            }
            return FormulaValue.ToBoolean(right.Evaluate(readings), "Operator &&");
        }
        if (operatorText == "||")
        {
            if (FormulaValue.ToBoolean(left.Evaluate(readings), "Operator ||"))
            {
                return true;
            }
            return FormulaValue.ToBoolean(right.Evaluate(readings), "Operator ||");
        }

        var leftValue = left.Evaluate(readings);
        var rightValue = right.Evaluate(readings);
        switch (operatorText)
        {
            case "==":
                return FormulaValue.AreEqual(leftValue, rightValue);
            case "!=":
                return !FormulaValue.AreEqual(leftValue, rightValue);
            case "<":
                return FormulaValue.ToNumber(leftValue, "Operator <") < FormulaValue.ToNumber(rightValue, "Operator <");
            case ">":
                return FormulaValue.ToNumber(leftValue, "Operator >") > FormulaValue.ToNumber(rightValue, "Operator >");
            case "<=":
                return FormulaValue.ToNumber(leftValue, "Operator <=") <= FormulaValue.ToNumber(rightValue, "Operator <=");
            case ">=":
                return FormulaValue.ToNumber(leftValue, "Operator >=") >= FormulaValue.ToNumber(rightValue, "Operator >=");
            case "+":
                if (leftValue is string || rightValue is string)
                {
                    return FormulaValue.ToText(leftValue) + FormulaValue.ToText(rightValue);
                }
                return FormulaValue.ToNumber(leftValue, "Operator +") + FormulaValue.ToNumber(rightValue, "Operator +");
            case "-":
                return FormulaValue.ToNumber(leftValue, "Operator -") - FormulaValue.ToNumber(rightValue, "Operator -");
            case "*":
                return FormulaValue.ToNumber(leftValue, "Operator *") * FormulaValue.ToNumber(rightValue, "Operator *");
            case "/":
                var divisor = FormulaValue.ToNumber(rightValue, "Operator /");
                if (divisor == 0m)
                {
                    throw new FormulaException("Division by zero.");
                }
                return FormulaValue.ToNumber(leftValue, "Operator /") / divisor;
            case "%":
                var modulus = FormulaValue.ToNumber(rightValue, "Operator %");
                if (modulus == 0m)
                {
                    throw new FormulaException("Division by zero.");
                }
                return FormulaValue.ToNumber(leftValue, "Operator %") % modulus;
            default:
                throw new FormulaException($"Unknown operator {operatorText}.");
        }
    }
}

internal sealed class FunctionNode(string name, IReadOnlyList<FormulaNode> arguments) : FormulaNode
{
    public override object? Evaluate(IPointReadings readings)
    {
        // Iif only calculates the branch that is used.
        if (name == "IIF")
        {
            var condition = FormulaValue.ToBoolean(arguments[0].Evaluate(readings), "Iif");
            if (condition)
            {
                return arguments[1].Evaluate(readings);
            }
            return arguments[2].Evaluate(readings);
        }

        var values = new List<object?>();
        foreach (var argument in arguments)
        {
            values.Add(argument.Evaluate(readings));
        }
        switch (name)
        {
            case "ABS":
                return Math.Abs(FormulaValue.ToNumber(values[0], "Abs"));
            case "FLOOR":
                return Math.Floor(FormulaValue.ToNumber(values[0], "Floor"));
            case "CEILING":
                return Math.Ceiling(FormulaValue.ToNumber(values[0], "Ceiling"));
            case "ROUND":
                var digits = 0;
                if (values.Count == 2)
                {
                    digits = (int)FormulaValue.ToNumber(values[1], "Round");
                }
                return Math.Round(FormulaValue.ToNumber(values[0], "Round"), Math.Clamp(digits, 0, 10), MidpointRounding.AwayFromZero);
            case "MIN":
                return values.Select(value => FormulaValue.ToNumber(value, "Min")).Min();
            case "MAX":
                return values.Select(value => FormulaValue.ToNumber(value, "Max")).Max();
            case "LEN":
                return (decimal)FormulaValue.ToText(values[0]).Length;
            case "UPPER":
                return FormulaValue.ToText(values[0]).ToUpperInvariant();
            case "LOWER":
                return FormulaValue.ToText(values[0]).ToLowerInvariant();
            case "TRIM":
                return FormulaValue.ToText(values[0]).Trim();
            case "CONTAINS":
                return FormulaValue.ToText(values[0]).Contains(FormulaValue.ToText(values[1]), StringComparison.OrdinalIgnoreCase);
            case "STARTSWITH":
                return FormulaValue.ToText(values[0]).StartsWith(FormulaValue.ToText(values[1]), StringComparison.OrdinalIgnoreCase);
            case "ENDSWITH":
                return FormulaValue.ToText(values[0]).EndsWith(FormulaValue.ToText(values[1]), StringComparison.OrdinalIgnoreCase);
            case "NUMBER":
                return FormulaValue.ToNumber(values[0], "Number");
            case "TEXT":
                return FormulaValue.ToText(values[0]);
            case "ISNULL":
                return values[0] is null;
            default:
                throw new FormulaException($"Unknown function {name}.");
        }
    }
}

// ---- parser ------------------------------------------------------------------------------------

internal sealed class FormulaParser(string text)
{
    private static readonly Dictionary<string, (int Minimum, int Maximum)> FunctionArguments = new()
    {
        ["ABS"] = (1, 1), ["FLOOR"] = (1, 1), ["CEILING"] = (1, 1), ["ROUND"] = (1, 2),
        ["MIN"] = (1, 20), ["MAX"] = (1, 20), ["LEN"] = (1, 1), ["UPPER"] = (1, 1), ["LOWER"] = (1, 1),
        ["TRIM"] = (1, 1), ["CONTAINS"] = (2, 2), ["STARTSWITH"] = (2, 2), ["ENDSWITH"] = (2, 2),
        ["IIF"] = (3, 3), ["NUMBER"] = (1, 1), ["TEXT"] = (1, 1), ["ISNULL"] = (1, 1),
    };

    private const int MaximumDepth = 40;

    private int _position;
    private int _depth;
    private readonly List<string> _pointAliases = [];

    public IReadOnlyList<string> PointAliases => _pointAliases;

    public FormulaNode ParseAll()
    {
        var root = ParseOr();
        SkipSpaces();
        if (_position < text.Length)
        {
            throw Error($"Unexpected '{text[_position]}'");
        }
        return root;
    }

    private FormulaNode ParseOr()
    {
        var left = ParseAnd();
        while (TryRead("||"))
        {
            left = new BinaryNode("||", left, ParseAnd());
        }
        return left;
    }

    private FormulaNode ParseAnd()
    {
        var left = ParseEquality();
        while (TryRead("&&"))
        {
            left = new BinaryNode("&&", left, ParseEquality());
        }
        return left;
    }

    private FormulaNode ParseEquality()
    {
        var left = ParseRelational();
        while (true)
        {
            if (TryRead("=="))
            {
                left = new BinaryNode("==", left, ParseRelational());
            }
            else if (TryRead("!="))
            {
                left = new BinaryNode("!=", left, ParseRelational());
            }
            else
            {
                return left;
            }
        }
    }

    private FormulaNode ParseRelational()
    {
        var left = ParseAdditive();
        while (true)
        {
            string? operatorText = null;
            if (TryRead("<="))
            {
                operatorText = "<=";
            }
            else if (TryRead(">="))
            {
                operatorText = ">=";
            }
            else if (TryRead("<"))
            {
                operatorText = "<";
            }
            else if (TryRead(">"))
            {
                operatorText = ">";
            }
            if (operatorText is null)
            {
                return left;
            }
            left = new BinaryNode(operatorText, left, ParseAdditive());
        }
    }

    private FormulaNode ParseAdditive()
    {
        var left = ParseMultiplicative();
        while (true)
        {
            if (TryRead("+"))
            {
                left = new BinaryNode("+", left, ParseMultiplicative());
            }
            else if (TryRead("-"))
            {
                left = new BinaryNode("-", left, ParseMultiplicative());
            }
            else
            {
                return left;
            }
        }
    }

    private FormulaNode ParseMultiplicative()
    {
        var left = ParseUnary();
        while (true)
        {
            if (TryRead("*"))
            {
                left = new BinaryNode("*", left, ParseUnary());
            }
            else if (TryRead("/"))
            {
                left = new BinaryNode("/", left, ParseUnary());
            }
            else if (TryRead("%"))
            {
                left = new BinaryNode("%", left, ParseUnary());
            }
            else
            {
                return left;
            }
        }
    }

    private FormulaNode ParseUnary()
    {
        SkipSpaces();
        // A single "!" is "not"; "!=" never starts an operand.
        if (_position < text.Length && text[_position] == '!' && !StartsWith("!="))
        {
            _position++;
            return new UnaryNode("!", ParseUnary());
        }
        if (TryRead("-"))
        {
            return new UnaryNode("-", ParseUnary());
        }
        return ParsePrimary();
    }

    private FormulaNode ParsePrimary()
    {
        SkipSpaces();
        if (_position >= text.Length)
        {
            throw Error("The formula ends too early");
        }
        _depth++;
        if (_depth > MaximumDepth)
        {
            throw Error("The formula is nested too deeply");
        }
        try
        {
            var current = text[_position];
            if (current == '(')
            {
                _position++;
                var inner = ParseOr();
                Expect(')');
                return inner;
            }
            if (current == '{')
            {
                return ParsePointReference();
            }
            if (current == '\'' || current == '"')
            {
                return new LiteralNode(ReadString(current));
            }
            if (char.IsAsciiDigit(current) || current == '.')
            {
                return new LiteralNode(ReadNumber());
            }
            if (char.IsAsciiLetter(current))
            {
                return ParseWord();
            }
            throw Error($"Unexpected '{current}'");
        }
        finally
        {
            _depth--;
        }
    }

    private FormulaNode ParseWord()
    {
        var start = _position;
        while (_position < text.Length && (char.IsAsciiLetterOrDigit(text[_position]) || text[_position] == '_'))
        {
            _position++;
        }
        var word = text[start.._position];
        var upperWord = word.ToUpperInvariant();
        if (upperWord == "TRUE")
        {
            return new LiteralNode(true);
        }
        if (upperWord == "FALSE")
        {
            return new LiteralNode(false);
        }
        if (upperWord == "NULL")
        {
            return new LiteralNode(null);
        }
        if (!FunctionArguments.TryGetValue(upperWord, out var argumentRange))
        {
            throw Error($"Unknown word '{word}'. Point references are written in braces, for example {{Line1\\Counter}}");
        }
        SkipSpaces();
        Expect('(');
        var arguments = new List<FormulaNode>();
        SkipSpaces();
        if (_position < text.Length && text[_position] == ')')
        {
            _position++;
        }
        else
        {
            while (true)
            {
                arguments.Add(ParseOr());
                SkipSpaces();
                if (_position < text.Length && text[_position] == ',')
                {
                    _position++;
                    continue;
                }
                Expect(')');
                break;
            }
        }
        if (arguments.Count < argumentRange.Minimum || arguments.Count > argumentRange.Maximum)
        {
            throw Error($"Function {word} needs {DescribeArgumentCount(argumentRange)}");
        }
        return new FunctionNode(upperWord, arguments);
    }

    private static string DescribeArgumentCount((int Minimum, int Maximum) range)
    {
        if (range.Minimum == range.Maximum)
        {
            return range.Minimum == 1 ? "1 argument" : $"{range.Minimum} arguments";
        }
        return $"{range.Minimum} to {range.Maximum} arguments";
    }

    private FormulaNode ParsePointReference()
    {
        var closing = text.IndexOf('}', _position);
        if (closing < 0)
        {
            throw Error("A point reference is missing its closing brace");
        }
        var inside = text[(_position + 1)..closing].Trim();
        _position = closing + 1;
        if (inside.Length == 0)
        {
            throw Error("A point reference is empty");
        }
        var property = PointProperty.Value;
        var lastDot = inside.LastIndexOf('.');
        if (lastDot > 0 && Enum.TryParse<PointProperty>(inside[(lastDot + 1)..], ignoreCase: true, out var parsedProperty)
            && Enum.IsDefined(parsedProperty))
        {
            property = parsedProperty;
            inside = inside[..lastDot];
        }
        var alias = inside.Trim();
        if (alias.Length == 0 || alias.StartsWith('\\') || alias.EndsWith('\\'))
        {
            throw Error($"'{alias}' is not a point alias. Use Connection\\Group\\Point or Connection\\Point");
        }
        if (!_pointAliases.Contains(alias, StringComparer.OrdinalIgnoreCase))
        {
            _pointAliases.Add(alias);
        }
        return new PointNode(alias, property);
    }

    private string ReadString(char quote)
    {
        _position++;
        var builder = new System.Text.StringBuilder();
        while (_position < text.Length)
        {
            var current = text[_position];
            if (current == quote)
            {
                // A doubled quote inside the text stands for one quote.
                if (_position + 1 < text.Length && text[_position + 1] == quote)
                {
                    builder.Append(quote);
                    _position += 2;
                    continue;
                }
                _position++;
                return builder.ToString();
            }
            builder.Append(current);
            _position++;
        }
        throw Error("A text is missing its closing quote");
    }

    private decimal ReadNumber()
    {
        var start = _position;
        while (_position < text.Length && (char.IsAsciiDigit(text[_position]) || text[_position] == '.'))
        {
            _position++;
        }
        var numberText = text[start.._position];
        if (!decimal.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            throw Error($"'{numberText}' is not a number");
        }
        return number;
    }

    private bool TryRead(string token)
    {
        SkipSpaces();
        if (!StartsWith(token))
        {
            return false;
        }
        // "<" must not swallow the start of "<=", and "!" belongs to "!=" - the callers test the longer tokens first.
        _position += token.Length;
        return true;
    }

    private bool StartsWith(string token)
    {
        return string.CompareOrdinal(text, _position, token, 0, token.Length) == 0;
    }

    private void Expect(char expected)
    {
        SkipSpaces();
        if (_position >= text.Length || text[_position] != expected)
        {
            throw Error($"Expected '{expected}'");
        }
        _position++;
    }

    private void SkipSpaces()
    {
        while (_position < text.Length && char.IsWhiteSpace(text[_position]))
        {
            _position++;
        }
    }

    private FormulaException Error(string message)
    {
        return new FormulaException($"{message} (at position {_position + 1}).");
    }
}
