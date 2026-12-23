using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.ProcessEngine.Activities;

/// <summary>Sets process variables from expressions: one "name = expression" per line.</summary>
internal sealed class SetVariablesActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.SetVariables,
        "Set variables",
        ActivityCategories.Flow,
        "Calculates values and stores them in variables.",
        "edit",
        [
            new ActivitySettingInfo(
                "assignments",
                "Assignments",
                ActivitySettingKind.MultilineText,
                true,
                "One per line: name = expression. For example: total = good + scrap"),
        ],
        []);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        foreach (var line in AssignmentLines(node.Setting("assignments")))
        {
            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                yield return $"assignment '{line}' needs the form name = expression.";
                continue;
            }
            var variableName = line[..separatorIndex].Trim();
            if (!ProcessVariables.IsValidName(variableName) || ProcessVariables.IsReserved(variableName))
            {
                yield return $"'{variableName}' is not a variable name that can be written.";
            }
            if (ExpressionParser.SyntaxError(line[(separatorIndex + 1)..]) is { } syntaxError)
            {
                yield return $"assignment '{line}': {syntaxError}";
            }
        }
    }

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var assigned = new List<string>();
        foreach (var line in AssignmentLines(context.Setting("assignments")))
        {
            var separatorIndex = line.IndexOf('=');
            var variableName = line[..separatorIndex].Trim();
            var value = context.Evaluate(line[(separatorIndex + 1)..]);
            context.SetVariable(variableName, value);
            assigned.Add($"{variableName}={ExpressionValues.AsText(value)}");
        }
        return Task.FromResult(ActivityResult.Next(null, string.Join(", ", assigned)));
    }

    private static IEnumerable<string> AssignmentLines(string? text)
    {
        return (text ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal));
    }
}

/// <summary>Evaluates a condition; the connections "true" and "false" follow.</summary>
internal sealed class ConditionActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Condition,
        "Condition",
        ActivityCategories.Flow,
        "Checks a condition: the step ends with the outcome 'true' or 'false'.",
        "help",
        [new ActivitySettingInfo("conditionExpression", "Condition", ActivitySettingKind.Expression, true, "For example: torque >= 18.5 and torque <= 21.5")],
        ["true", "false"]);

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var isTrue = ExpressionValues.AsCondition(context.EvaluateSetting("conditionExpression"), "condition");
        var outcome = isTrue ? "true" : "false";
        return Task.FromResult(ActivityResult.Next(outcome, $"condition is {outcome}"));
    }
}

/// <summary>Waits for a number of seconds.</summary>
internal sealed class DelayActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Delay,
        "Delay",
        ActivityCategories.Flow,
        "Waits for a number of seconds, then continues.",
        "clock",
        [new ActivitySettingInfo("seconds", "Seconds", ActivitySettingKind.Number, true, "Between 1 and 2,592,000 (30 days)")],
        []);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        if (node.Setting("seconds") is { } text && (!ExpressionValues.TryNumber(text, out var seconds) || seconds < 1 || seconds > 2592000))
        {
            yield return "'Seconds' must be a number between 1 and 2592000.";
        }
    }

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        if (context.IsResumed)
        {
            return Task.FromResult(ActivityResult.Next(null, "delay over"));
        }
        var seconds = context.NumberSetting("seconds") ?? 1;
        var dueAtUtc = context.Now.AddSeconds((double)seconds);
        return Task.FromResult(WaitUntil(dueAtUtc, $"Delay {seconds:0.##} s"));
    }

    internal static ActivityResult WaitUntil(DateTimeOffset dueAtUtc, string title)
    {
        var timer = new ProcessTaskData(ProcessTaskKind.Timer, title, null, null, null, null, dueAtUtc, null, null, null, null, null, false);
        return ActivityResult.WaitForThenCheck(timer, $"waiting until {dueAtUtc:u}");
    }
}

/// <summary>Waits until a point in time given by an expression.</summary>
internal sealed class TimerActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Timer,
        "Timer",
        ActivityCategories.Flow,
        "Waits until a point in time (an expression that gives a date), for example the end of a curing time.",
        "alarm",
        [new ActivitySettingInfo("dueExpression", "Wait until", ActivitySettingKind.Expression, true, "For example: addHours(startedAt, 8)")],
        []);

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        if (context.IsResumed)
        {
            return Task.FromResult(ActivityResult.Next(null, "timer elapsed"));
        }
        var dueValue = context.EvaluateSetting("dueExpression");
        if (!ExpressionValues.TryDate(dueValue, out var dueAtUtc))
        {
            return Task.FromResult(ActivityResult.Fail($"'{ExpressionValues.AsText(dueValue)}' is not a date."));
        }
        if (dueAtUtc <= context.Now)
        {
            return Task.FromResult(ActivityResult.Next(null, "the time has already passed"));
        }
        return Task.FromResult(DelayActivity.WaitUntil(dueAtUtc.ToUniversalTime(), "Timer"));
    }
}

/// <summary>Waits for a named event, optionally for one correlation key (for example an order number).</summary>
internal sealed class WaitForEventActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.WaitForEvent,
        "Wait for event",
        ActivityCategories.Flow,
        "Waits until an event with this name is published (by another process, a module or the API). The event data is available as event.* variables.",
        "bell",
        [
            new ActivitySettingInfo("eventName", "Event name", ActivitySettingKind.Text, true, "For example: quality.release.confirmed"),
            new ActivitySettingInfo("correlationExpression", "Correlation key", ActivitySettingKind.Expression, false, "Only events with this key resume the process, for example: orderNumber"),
            new ActivitySettingInfo("timeoutMinutes", "Time limit (minutes)", ActivitySettingKind.Number, false, "Continue with outcome 'timeout' after this time"),
        ],
        ["received", "timeout"]);

    public Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var correlationValue = context.EvaluateSetting("correlationExpression");
        var correlationKey = correlationValue is null ? null : ExpressionValues.AsText(correlationValue);
        var timeoutMinutes = context.NumberSetting("timeoutMinutes");
        var task = new ProcessTaskData(
            ProcessTaskKind.Event,
            $"Waiting for {context.Setting("eventName")}",
            null,
            null,
            null,
            null,
            timeoutMinutes is { } minutes ? context.Now.AddMinutes((double)minutes) : null,
            null,
            null,
            context.Setting("eventName"),
            correlationKey,
            null,
            false);
        return Task.FromResult(ActivityResult.WaitFor(task, $"waiting for event {context.Setting("eventName")}"));
    }
}

/// <summary>Starts another process and waits until it ends; its outputs are copied back.</summary>
internal sealed class SubprocessActivity : IProcessActivity
{
    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.Subprocess,
        "Subprocess",
        ActivityCategories.Flow,
        "Runs another process (its active version) and continues when it has ended. Its output variables are copied back.",
        "sitemap",
        [
            new ActivitySettingInfo("processCode", "Process", ActivitySettingKind.ProcessCode, true),
            new ActivitySettingInfo("inputs", "Inputs", ActivitySettingKind.MultilineText, false, "One per line: childVariable = expression"),
        ],
        ["completed", "failed"]);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        foreach (var line in (node.Setting("inputs") ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                yield return $"input '{line}' needs the form childVariable = expression.";
            }
            else if (ExpressionParser.SyntaxError(line[(separatorIndex + 1)..]) is { } syntaxError)
            {
                yield return $"input '{line}': {syntaxError}";
            }
        }
    }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        if (context.SubprocessDepth >= 5)
        {
            return ActivityResult.Fail("Subprocesses are nested too deeply (at most 5 levels).");
        }
        var inputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in (context.Setting("inputs") ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separatorIndex = line.IndexOf('=');
            inputs[line[..separatorIndex].Trim()] = context.Evaluate(line[(separatorIndex + 1)..]);
        }
        var result = await context.Host.StartSubprocessAsync(context, context.RequiredSetting("processCode"), inputs, cancellationToken);
        if (result.FailureMessage is not null)
        {
            return ActivityResult.Fail(result.FailureMessage);
        }
        if (result.IsCompleted)
        {
            foreach (var (name, value) in result.Outputs)
            {
                context.SetVariable(name, value);
            }
            return ActivityResult.Next("completed", $"subprocess {result.InstanceNumber} completed");
        }
        var task = new ProcessTaskData(
            ProcessTaskKind.Subprocess,
            $"Subprocess {result.InstanceNumber}",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            result.InstanceId,
            false);
        return ActivityResult.WaitFor(task, $"waiting for subprocess {result.InstanceNumber}");
    }
}
