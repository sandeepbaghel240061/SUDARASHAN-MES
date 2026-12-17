using System.Globalization;

namespace MES.Domain.Machines;

/// <summary>
/// Pure rules for interpreting tag values: numbers and booleans, scaling, alarm conditions, counter increments and
/// the machine state derived from the state signals.
/// </summary>
public static class SignalProcessing
{
    /// <summary>Reads a number from a tag value. Booleans count as 1 and 0. Returns null for text.</summary>
    public static decimal? ParseNumber(string? value)
    {
        if (value is null)
        {
            return null;
        }
        var text = value.Trim();
        if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase))
        {
            return 1m;
        }
        if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase))
        {
            return 0m;
        }
        var isNumber = decimal.TryParse(
            text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var number);
        if (isNumber)
        {
            return number;
        }
        return null;
    }

    /// <summary>True for "true" and any non-zero number; false for "false", zero and text.</summary>
    public static bool IsTrue(string? value)
    {
        var number = ParseNumber(value);
        if (number is null)
        {
            return false;
        }
        return number.Value != 0m;
    }

    /// <summary>Engineering value = raw × scale factor + offset. Non-numeric values are returned unchanged.</summary>
    public static string Scale(string rawValue, TagDataType dataType, decimal scaleFactor, decimal offset)
    {
        if (dataType is TagDataType.Boolean or TagDataType.String)
        {
            return rawValue;
        }
        var rawNumber = ParseNumber(rawValue);
        if (rawNumber is null)
        {
            return rawValue;
        }
        if (scaleFactor == 1m && offset == 0m)
        {
            return FormatNumber(rawNumber.Value);
        }
        var scaledNumber = rawNumber.Value * scaleFactor + offset;
        return FormatNumber(scaledNumber);
    }

    /// <summary>Converts an engineering value back to the raw value written to the controller.</summary>
    public static string Unscale(string engineeringValue, TagDataType dataType, decimal scaleFactor, decimal offset)
    {
        if (dataType is TagDataType.Boolean or TagDataType.String)
        {
            return engineeringValue;
        }
        var engineeringNumber = ParseNumber(engineeringValue)
            ?? throw new Common.DomainException($"'{engineeringValue}' is not a number.");
        var rawNumber = (engineeringNumber - offset) / scaleFactor;
        return FormatNumber(rawNumber);
    }

    public static string FormatNumber(decimal number)
    {
        return number.ToString("0.############", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Evaluates "value condition threshold". Ordering conditions compare numbers. Equality compares numbers when
    /// both sides are numeric (so "1", "1.0" and "true" are equal), otherwise text without regard to case.
    /// </summary>
    public static bool Evaluate(AlarmCondition condition, string? value, string threshold)
    {
        var valueNumber = ParseNumber(value);
        var thresholdNumber = ParseNumber(threshold);
        var bothNumeric = valueNumber is not null && thresholdNumber is not null;

        switch (condition)
        {
            case AlarmCondition.Equal:
                if (bothNumeric)
                {
                    return valueNumber!.Value == thresholdNumber!.Value;
                }
                return string.Equals(value?.Trim(), threshold.Trim(), StringComparison.OrdinalIgnoreCase);
            case AlarmCondition.NotEqual:
                if (bothNumeric)
                {
                    return valueNumber!.Value != thresholdNumber!.Value;
                }
                return !string.Equals(value?.Trim(), threshold.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        if (!bothNumeric)
        {
            return false;
        }
        switch (condition)
        {
            case AlarmCondition.GreaterThan:
                return valueNumber!.Value > thresholdNumber!.Value;
            case AlarmCondition.GreaterOrEqual:
                return valueNumber!.Value >= thresholdNumber!.Value;
            case AlarmCondition.LessThan:
                return valueNumber!.Value < thresholdNumber!.Value;
            case AlarmCondition.LessOrEqual:
                return valueNumber!.Value <= thresholdNumber!.Value;
            default:
                return false;
        }
    }

    /// <summary>
    /// Units counted since the previous reading of a counter. The first reading only sets the baseline. A value
    /// lower than the previous one means the controller reset the counter (or it rolled over), so the new value
    /// itself is the count since the reset.
    /// </summary>
    public static decimal CounterIncrement(decimal? previousValue, decimal currentValue)
    {
        if (previousValue is null)
        {
            return 0m;
        }
        if (currentValue >= previousValue.Value)
        {
            return currentValue - previousValue.Value;
        }
        return currentValue;
    }

    /// <summary>
    /// The machine state from the connection and the state signals, in priority order: offline, down (fault),
    /// setup, running, idle. Unknown when the connection is up but no state signal is configured or received.
    /// </summary>
    public static MachineState DeriveState(bool isConnected, bool? isRunning, bool? hasFault, bool? isInSetup)
    {
        if (!isConnected)
        {
            return MachineState.Offline;
        }
        if (hasFault == true)
        {
            return MachineState.Down;
        }
        if (isInSetup == true)
        {
            return MachineState.Setup;
        }
        if (isRunning == true)
        {
            return MachineState.Running;
        }
        if (isRunning == false)
        {
            return MachineState.Idle;
        }
        return MachineState.Unknown;
    }

    /// <summary>True when the change between two values is at least the deadband (always true for text or a zero deadband).</summary>
    public static bool ExceedsDeadband(string? previousValue, string currentValue, decimal deadband)
    {
        if (previousValue is null)
        {
            return true;
        }
        if (deadband <= 0m)
        {
            return previousValue != currentValue;
        }
        var previousNumber = ParseNumber(previousValue);
        var currentNumber = ParseNumber(currentValue);
        if (previousNumber is null || currentNumber is null)
        {
            return previousValue != currentValue;
        }
        var change = Math.Abs(currentNumber.Value - previousNumber.Value);
        return change >= deadband;
    }
}
