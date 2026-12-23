using System.Text.RegularExpressions;
using MES.Domain.Common;

namespace MES.Domain.ProcessEngine.Expressions;

/// <summary>Description of a function of the expression language, shown in the editors.</summary>
public sealed record ExpressionFunctionInfo(string Name, int MinimumArguments, int MaximumArguments, string Usage, string Description);

/// <summary>
/// The fixed list of functions expressions may call. None of them has side effects or reaches outside the values
/// given to it. Regular expressions run with a time limit.
/// </summary>
public static class ExpressionFunctions
{
    private const int Unlimited = 32;
    private static readonly TimeSpan RegularExpressionTimeout = TimeSpan.FromMilliseconds(100);

    public static IReadOnlyList<ExpressionFunctionInfo> All { get; } =
    [
        new("contains", 2, 2, "contains(text, part)", "True when the text contains the part (not case-sensitive)."),
        new("startswith", 2, 2, "startsWith(text, prefix)", "True when the text starts with the prefix (not case-sensitive)."),
        new("endswith", 2, 2, "endsWith(text, suffix)", "True when the text ends with the suffix (not case-sensitive)."),
        new("matches", 2, 2, "matches(text, pattern)", "True when the text matches the regular expression (whole text)."),
        new("len", 1, 1, "len(text)", "Number of characters."),
        new("upper", 1, 1, "upper(text)", "Upper-case text."),
        new("lower", 1, 1, "lower(text)", "Lower-case text."),
        new("trim", 1, 1, "trim(text)", "Text without leading and trailing spaces."),
        new("substring", 2, 3, "substring(text, start, length)", "Part of the text; start counts from 0."),
        new("isempty", 1, 1, "isEmpty(value)", "True when the value is null or empty text."),
        new("isnull", 1, 1, "isNull(value)", "True when the value is null."),
        new("coalesce", 1, Unlimited, "coalesce(a, b, ...)", "The first value that is not null."),
        new("if", 3, 3, "if(condition, whenTrue, whenFalse)", "Chooses a value."),
        new("in", 2, Unlimited, "in(value, a, b, ...)", "True when the value equals one of the others."),
        new("between", 3, 3, "between(value, low, high)", "True when low <= value <= high."),
        new("number", 1, 1, "number(value)", "Converts text to a number (null when it is not a number)."),
        new("text", 1, 1, "text(value)", "Converts a value to text."),
        new("round", 1, 2, "round(number, decimals)", "Rounds half away from zero."),
        new("floor", 1, 1, "floor(number)", "Largest whole number not above the number."),
        new("ceiling", 1, 1, "ceiling(number)", "Smallest whole number not below the number."),
        new("abs", 1, 1, "abs(number)", "Absolute value."),
        new("min", 1, Unlimited, "min(a, b, ...)", "Smallest value (nulls ignored)."),
        new("max", 1, Unlimited, "max(a, b, ...)", "Largest value (nulls ignored)."),
        new("now", 0, 0, "now()", "Current date and time (UTC)."),
        new("today", 0, 0, "today()", "Start of the current day (UTC)."),
        new("date", 1, 1, "date(text)", "Reads an ISO 8601 date or date-time."),
        new("adddays", 2, 2, "addDays(date, days)", "Date plus a number of days (may be negative or fractional)."),
        new("addhours", 2, 2, "addHours(date, hours)", "Date plus a number of hours."),
        new("daysbetween", 2, 2, "daysBetween(from, to)", "Days from the first to the second date (fractional)."),
        new("hoursbetween", 2, 2, "hoursBetween(from, to)", "Hours from the first to the second date (fractional)."),
    ];

    private static readonly Dictionary<string, ExpressionFunctionInfo> FunctionsByName =
        All.ToDictionary(function => function.Name, StringComparer.OrdinalIgnoreCase);

    public static bool IsKnown(string functionName) => FunctionsByName.ContainsKey(functionName);

    public static void CheckArgumentCount(string functionName, int argumentCount)
    {
        var function = FunctionsByName[functionName];
        if (argumentCount < function.MinimumArguments || argumentCount > function.MaximumArguments)
        {
            throw new DomainException($"Function {function.Usage} is called with {argumentCount} argument(s).");
        }
    }

    public static object? Call(string functionName, IReadOnlyList<object?> arguments, DateTimeOffset now)
    {
        switch (functionName)
        {
            case "contains":
                return Text(arguments[0]).Contains(Text(arguments[1]), StringComparison.OrdinalIgnoreCase);
            case "startswith":
                return Text(arguments[0]).StartsWith(Text(arguments[1]), StringComparison.OrdinalIgnoreCase);
            case "endswith":
                return Text(arguments[0]).EndsWith(Text(arguments[1]), StringComparison.OrdinalIgnoreCase);
            case "matches":
                return Matches(arguments[0], arguments[1]);
            case "len":
                return (decimal)Text(arguments[0]).Length;
            case "upper":
                return Text(arguments[0]).ToUpperInvariant();
            case "lower":
                return Text(arguments[0]).ToLowerInvariant();
            case "trim":
                return Text(arguments[0]).Trim();
            case "substring":
                return Substring(arguments);
            case "isempty":
                return arguments[0] is null || (arguments[0] is string text && text.Length == 0);
            case "isnull":
                return arguments[0] is null;
            case "coalesce":
                return arguments.FirstOrDefault(argument => argument is not null);
            case "in":
                return arguments.Skip(1).Any(candidate => ExpressionValues.AreEqual(arguments[0], candidate));
            case "between":
                return Between(arguments[0], arguments[1], arguments[2]);
            case "number":
                return ExpressionValues.TryNumber(arguments[0], out var number) ? number : null;
            case "text":
                return arguments[0] is null ? null : ExpressionValues.AsText(arguments[0]);
            case "round":
                return Round(arguments);
            case "floor":
                return arguments[0] is null ? null : Math.Floor(ExpressionValues.AsNumber(arguments[0], "floor"));
            case "ceiling":
                return arguments[0] is null ? null : Math.Ceiling(ExpressionValues.AsNumber(arguments[0], "ceiling"));
            case "abs":
                return arguments[0] is null ? null : Math.Abs(ExpressionValues.AsNumber(arguments[0], "abs"));
            case "min":
                return Extreme(arguments, pickSmallest: true);
            case "max":
                return Extreme(arguments, pickSmallest: false);
            case "now":
                return now;
            case "today":
                return new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
            case "date":
                return ExpressionValues.TryDate(arguments[0], out var parsedDate) ? parsedDate : null;
            case "adddays":
                return AddTime(arguments, TimeSpan.FromDays(1), "addDays");
            case "addhours":
                return AddTime(arguments, TimeSpan.FromHours(1), "addHours");
            case "daysbetween":
                return Between(arguments, timeSpan => (decimal)timeSpan.TotalDays);
            case "hoursbetween":
                return Between(arguments, timeSpan => (decimal)timeSpan.TotalHours);
            default:
                throw new DomainException($"Unknown function '{functionName}'.");
        }
    }

    private static string Text(object? value) => ExpressionValues.AsText(value);

    private static bool Matches(object? textValue, object? patternValue)
    {
        if (textValue is null)
        {
            return false;
        }
        try
        {
            return Regex.IsMatch(
                Text(textValue),
                $"^(?:{Text(patternValue)})$",
                RegexOptions.CultureInvariant,
                RegularExpressionTimeout);
        }
        catch (ArgumentException)
        {
            throw new DomainException($"'{Text(patternValue)}' is not a valid regular expression.");
        }
        catch (RegexMatchTimeoutException)
        {
            throw new DomainException("The regular expression took too long.");
        }
    }

    private static object? Substring(IReadOnlyList<object?> arguments)
    {
        if (arguments[0] is null)
        {
            return null;
        }
        var text = Text(arguments[0]);
        var start = (int)Math.Clamp(ExpressionValues.AsNumber(arguments[1], "substring"), 0, text.Length);
        var length = arguments.Count > 2
            ? (int)Math.Clamp(ExpressionValues.AsNumber(arguments[2], "substring"), 0, text.Length - start)
            : text.Length - start;
        return text.Substring(start, length);
    }

    private static bool Between(object? value, object? low, object? high)
    {
        var lowComparison = ExpressionValues.CompareValues(value, low);
        var highComparison = ExpressionValues.CompareValues(value, high);
        return lowComparison is >= 0 && highComparison is <= 0;
    }

    private static object? Round(IReadOnlyList<object?> arguments)
    {
        if (arguments[0] is null)
        {
            return null;
        }
        var number = ExpressionValues.AsNumber(arguments[0], "round");
        var decimals = arguments.Count > 1 ? (int)ExpressionValues.AsNumber(arguments[1], "round") : 0;
        return Math.Round(number, Math.Clamp(decimals, 0, 12), MidpointRounding.AwayFromZero);
    }

    private static object? Extreme(IReadOnlyList<object?> arguments, bool pickSmallest)
    {
        object? best = null;
        foreach (var argument in arguments)
        {
            if (argument is null)
            {
                continue;
            }
            if (best is null)
            {
                best = argument;
                continue;
            }
            var comparison = ExpressionValues.CompareValues(argument, best);
            if (comparison is { } order && (pickSmallest ? order < 0 : order > 0))
            {
                best = argument;
            }
        }
        return best;
    }

    private static object? AddTime(IReadOnlyList<object?> arguments, TimeSpan unit, string functionName)
    {
        if (!ExpressionValues.TryDate(arguments[0], out var date) || arguments[1] is null)
        {
            return null;
        }
        var amount = ExpressionValues.AsNumber(arguments[1], functionName);
        return date.Add(unit * (double)amount);
    }

    private static object? Between(IReadOnlyList<object?> arguments, Func<TimeSpan, decimal> measure)
    {
        if (!ExpressionValues.TryDate(arguments[0], out var fromDate) || !ExpressionValues.TryDate(arguments[1], out var toDate))
        {
            return null;
        }
        return measure(toDate - fromDate);
    }
}
