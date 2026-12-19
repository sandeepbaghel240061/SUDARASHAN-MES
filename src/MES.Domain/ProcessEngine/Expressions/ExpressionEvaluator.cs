using System.Globalization;
using System.Text.Json;
using MES.Domain.Common;

namespace MES.Domain.ProcessEngine.Expressions;

/// <summary>
/// The values an expression can read: process variables or rule facts (names are not case-sensitive), and the
/// time used by <c>now()</c> and <c>today()</c>. A name that is not present reads as null.
/// </summary>
public sealed class ExpressionScope
{
    private readonly Dictionary<string, object?> values = new(StringComparer.OrdinalIgnoreCase);

    public ExpressionScope(DateTimeOffset now, IEnumerable<KeyValuePair<string, object?>>? initialValues = null)
    {
        Now = now;
        if (initialValues is not null)
        {
            foreach (var (name, value) in initialValues)
            {
                values[name] = ExpressionValues.Normalize(value);
            }
        }
    }

    public DateTimeOffset Now { get; }

    public object? this[string name] => values.TryGetValue(name, out var value) ? value : null;

    public bool Contains(string name) => values.ContainsKey(name);

    public void Set(string name, object? value)
    {
        values[name] = ExpressionValues.Normalize(value);
    }

    public IReadOnlyDictionary<string, object?> Values => values;
}

/// <summary>Evaluates parsed expressions. Values are null, decimal numbers, text, true/false or date-times.</summary>
public static class ExpressionEvaluator
{
    public static object? Evaluate(string expressionText, ExpressionScope scope)
    {
        return Evaluate(ExpressionParser.Parse(expressionText), scope);
    }

    /// <summary>Evaluates a condition: the result must be true, false or null (null counts as false).</summary>
    public static bool IsTrue(string expressionText, ExpressionScope scope)
    {
        var result = Evaluate(expressionText, scope);
        return ExpressionValues.AsCondition(result, expressionText);
    }

    public static object? Evaluate(ExpressionNode expression, ExpressionScope scope)
    {
        switch (expression)
        {
            case LiteralNode literal:
                return literal.Value;
            case VariableNode variable:
                return scope[variable.Name];
            case UnaryNode unary:
                return EvaluateUnary(unary, scope);
            case BinaryNode binary:
                return EvaluateBinary(binary, scope);
            case FunctionCallNode functionCall:
            {
                if (functionCall.FunctionName == "if")
                {
                    // Only the chosen branch is evaluated.
                    var condition = ExpressionValues.AsCondition(Evaluate(functionCall.Arguments[0], scope), "if");
                    return Evaluate(condition ? functionCall.Arguments[1] : functionCall.Arguments[2], scope);
                }
                var argumentValues = new List<object?>(functionCall.Arguments.Count);
                foreach (var argument in functionCall.Arguments)
                {
                    argumentValues.Add(Evaluate(argument, scope));
                }
                return ExpressionFunctions.Call(functionCall.FunctionName, argumentValues, scope.Now);
            }
            default:
                throw new DomainException("Unsupported expression.");
        }
    }

    private static object? EvaluateUnary(UnaryNode unary, ExpressionScope scope)
    {
        var operandValue = Evaluate(unary.Operand, scope);
        if (unary.Operator == "not")
        {
            return !ExpressionValues.AsCondition(operandValue, "not");
        }
        if (operandValue is null)
        {
            return null;
        }
        return -ExpressionValues.AsNumber(operandValue, "-");
    }

    private static object? EvaluateBinary(BinaryNode binary, ExpressionScope scope)
    {
        if (binary.Operator == "and")
        {
            var leftIsTrue = ExpressionValues.AsCondition(Evaluate(binary.Left, scope), "and");
            if (!leftIsTrue)
            {
                return false;
            }
            return ExpressionValues.AsCondition(Evaluate(binary.Right, scope), "and");
        }
        if (binary.Operator == "or")
        {
            var leftIsTrue = ExpressionValues.AsCondition(Evaluate(binary.Left, scope), "or");
            if (leftIsTrue)
            {
                return true;
            }
            return ExpressionValues.AsCondition(Evaluate(binary.Right, scope), "or");
        }

        var leftValue = Evaluate(binary.Left, scope);
        var rightValue = Evaluate(binary.Right, scope);
        switch (binary.Operator)
        {
            case "=":
                return ExpressionValues.AreEqual(leftValue, rightValue);
            case "!=":
                return !ExpressionValues.AreEqual(leftValue, rightValue);
            case "<":
            case "<=":
            case ">":
            case ">=":
                return Compare(binary.Operator, leftValue, rightValue);
            case "+":
                return Add(leftValue, rightValue);
            case "-":
                return Subtract(leftValue, rightValue);
            case "*":
            case "/":
            case "%":
                return Arithmetic(binary.Operator, leftValue, rightValue);
            default:
                throw new DomainException($"Unsupported operator '{binary.Operator}'.");
        }
    }

    private static bool Compare(string operatorText, object? leftValue, object? rightValue)
    {
        var comparison = ExpressionValues.CompareValues(leftValue, rightValue);
        if (comparison is not { } order)
        {
            return false;
        }
        return operatorText switch
        {
            "<" => order < 0,
            "<=" => order <= 0,
            ">" => order > 0,
            _ => order >= 0,
        };
    }

    private static object? Add(object? leftValue, object? rightValue)
    {
        if (leftValue is string || rightValue is string)
        {
            return ExpressionValues.AsText(leftValue) + ExpressionValues.AsText(rightValue);
        }
        if (leftValue is null || rightValue is null)
        {
            return null;
        }
        if (leftValue is DateTimeOffset date)
        {
            return date.AddDays((double)ExpressionValues.AsNumber(rightValue, "+"));
        }
        return ExpressionValues.AsNumber(leftValue, "+") + ExpressionValues.AsNumber(rightValue, "+");
    }

    private static object? Subtract(object? leftValue, object? rightValue)
    {
        if (leftValue is null || rightValue is null)
        {
            return null;
        }
        if (leftValue is DateTimeOffset leftDate && rightValue is DateTimeOffset rightDate)
        {
            return (decimal)(leftDate - rightDate).TotalDays;
        }
        if (leftValue is DateTimeOffset date)
        {
            return date.AddDays(-(double)ExpressionValues.AsNumber(rightValue, "-"));
        }
        return ExpressionValues.AsNumber(leftValue, "-") - ExpressionValues.AsNumber(rightValue, "-");
    }

    private static object? Arithmetic(string operatorText, object? leftValue, object? rightValue)
    {
        if (leftValue is null || rightValue is null)
        {
            return null;
        }
        var leftNumber = ExpressionValues.AsNumber(leftValue, operatorText);
        var rightNumber = ExpressionValues.AsNumber(rightValue, operatorText);
        if (operatorText == "*")
        {
            return leftNumber * rightNumber;
        }
        if (rightNumber == 0)
        {
            throw new DomainException("Division by zero.");
        }
        return operatorText == "/" ? leftNumber / rightNumber : leftNumber % rightNumber;
    }
}

/// <summary>Conversion and comparison of expression values.</summary>
public static class ExpressionValues
{
    /// <summary>Brings any .NET value to one of the expression types (null, decimal, string, bool, DateTimeOffset).</summary>
    public static object? Normalize(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case string or decimal or bool or DateTimeOffset:
                return value;
            case int integerValue:
                return (decimal)integerValue;
            case long longValue:
                return (decimal)longValue;
            case short shortValue:
                return (decimal)shortValue;
            case double doubleValue:
                return double.IsFinite(doubleValue) ? (decimal)doubleValue : null;
            case float floatValue:
                return float.IsFinite(floatValue) ? (decimal)floatValue : null;
            case DateTime dateTime:
                return new DateTimeOffset(DateTime.SpecifyKind(dateTime, dateTime.Kind == DateTimeKind.Unspecified ? DateTimeKind.Utc : dateTime.Kind));
            case DateOnly dateOnly:
                return new DateTimeOffset(dateOnly.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            case Guid guid:
                return guid.ToString();
            case Enum enumValue:
                return enumValue.ToString();
            case JsonElement jsonElement:
                return FromJson(jsonElement);
            default:
                return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }

    public static object? FromJson(JsonElement jsonElement)
    {
        return jsonElement.ValueKind switch
        {
            JsonValueKind.String => jsonElement.TryGetDateTimeOffset(out var date) && LooksLikeDate(jsonElement.GetString())
                ? date
                : jsonElement.GetString(),
            JsonValueKind.Number => jsonElement.TryGetDecimal(out var number) ? number : (decimal)jsonElement.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => jsonElement.GetRawText(),
        };
    }

    private static bool LooksLikeDate(string? text)
    {
        // Only ISO 8601 date-times with a time part are read back as dates, so codes like "2026" stay text.
        return text is { Length: >= 19 } && text[4] == '-' && text[7] == '-' && text[10] == 'T';
    }

    public static bool AsCondition(object? value, string context)
    {
        return value switch
        {
            null => false,
            bool boolean => boolean,
            string text when bool.TryParse(text, out var parsed) => parsed,
            _ => throw new DomainException($"'{context}' needs true or false, but got '{AsText(value)}'."),
        };
    }

    public static decimal AsNumber(object? value, string context)
    {
        if (TryNumber(value, out var number))
        {
            return number;
        }
        throw new DomainException($"'{context}' needs a number, but got '{AsText(value)}'.");
    }

    public static bool TryNumber(object? value, out decimal number)
    {
        switch (value)
        {
            case decimal decimalValue:
                number = decimalValue;
                return true;
            case bool:
                number = 0;
                return false;
            case string text:
                return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out number);
            default:
                number = 0;
                return false;
        }
    }

    public static string AsText(object? value)
    {
        return value switch
        {
            null => string.Empty,
            string text => text,
            decimal number => number.ToString("0.############", CultureInfo.InvariantCulture),
            bool boolean => boolean ? "true" : "false",
            DateTimeOffset date => date.ToString("O", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
        };
    }

    /// <summary>Equality: numbers by value, text without regard to case, a number and numeric text by value.</summary>
    public static bool AreEqual(object? leftValue, object? rightValue)
    {
        if (leftValue is null || rightValue is null)
        {
            return leftValue is null && rightValue is null;
        }
        if (leftValue is bool || rightValue is bool)
        {
            return TryBoolean(leftValue, out var leftBoolean)
                && TryBoolean(rightValue, out var rightBoolean)
                && leftBoolean == rightBoolean;
        }
        var comparison = CompareValues(leftValue, rightValue);
        return comparison == 0;
    }

    private static bool TryBoolean(object value, out bool boolean)
    {
        switch (value)
        {
            case bool booleanValue:
                boolean = booleanValue;
                return true;
            case string text:
                return bool.TryParse(text, out boolean);
            default:
                boolean = false;
                return false;
        }
    }

    /// <summary>Orders two values; null when they cannot be compared (a null, or text against a number that is not numeric).</summary>
    public static int? CompareValues(object? leftValue, object? rightValue)
    {
        if (leftValue is null || rightValue is null)
        {
            return null;
        }
        if (leftValue is DateTimeOffset || rightValue is DateTimeOffset)
        {
            if (TryDate(leftValue, out var leftDate) && TryDate(rightValue, out var rightDate))
            {
                return leftDate.CompareTo(rightDate);
            }
            return null;
        }
        if (leftValue is decimal || rightValue is decimal)
        {
            if (TryNumber(leftValue, out var leftNumber) && TryNumber(rightValue, out var rightNumber))
            {
                return leftNumber.CompareTo(rightNumber);
            }
            return null;
        }
        return string.Compare(AsText(leftValue), AsText(rightValue), StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryDate(object? value, out DateTimeOffset date)
    {
        switch (value)
        {
            case DateTimeOffset dateValue:
                date = dateValue;
                return true;
            case string text:
                return DateTimeOffset.TryParse(
                    text,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out date);
            default:
                date = default;
                return false;
        }
    }
}
