using System.Text;
using System.Text.RegularExpressions;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.ProcessEngine.Activities;

/// <summary>How the designer edits a setting of an activity.</summary>
public enum ActivitySettingKind
{
    Text = 1,
    /// <summary>Text where <c>{{expression}}</c> parts are replaced by their value, for example "Order {{orderNumber}}".</summary>
    Template = 2,
    /// <summary>An expression (setting names end in "Expression").</summary>
    Expression = 3,
    Number = 4,
    Boolean = 5,
    /// <summary>A role name (task assignment, notification).</summary>
    Role = 6,
    /// <summary>The code of another process.</summary>
    ProcessCode = 7,
    /// <summary>One of <see cref="ActivitySettingInfo.Choices"/>.</summary>
    Choice = 8,
    /// <summary>The name of a process variable that receives a value.</summary>
    Variable = 9,
    /// <summary>The id of another step of the same process.</summary>
    Step = 11,
    /// <summary>Several lines, for example variable assignments.</summary>
    MultilineText = 10,
}

public sealed record ActivitySettingInfo(
    string Name,
    string Label,
    ActivitySettingKind Kind,
    bool IsRequired = false,
    string? Help = null,
    IReadOnlyList<string>? Choices = null,
    string? DefaultValue = null);

/// <summary>
/// What the designer shows about an activity type: its name and category in the palette, its settings and the
/// outcomes it can end with (connections can be bound to an outcome). Activities that are listed but not executable
/// can be placed on the canvas but block deployment.
/// </summary>
public sealed record ActivityDescriptor(
    string Type,
    string DisplayName,
    string Category,
    string Description,
    string Icon,
    IReadOnlyList<ActivitySettingInfo> Settings,
    IReadOnlyList<string> Outcomes,
    bool IsExecutable = true,
    string? NotExecutableReason = null,
    bool IsCustom = false);

public enum ActivityResultKind
{
    /// <summary>Done: continue along the connection of the outcome.</summary>
    Continue = 1,
    /// <summary>Wait for a task (approval, input, timer, event, subprocess).</summary>
    Wait = 2,
    /// <summary>The step failed (retries, then the error path or the exception handler).</summary>
    Fail = 3,
}

/// <summary>What an activity returns to the engine.</summary>
public sealed record ActivityResult(
    ActivityResultKind Kind,
    string? Outcome,
    string? Message,
    ProcessTaskData? Task,
    bool ExecuteAgainOnResume)
{
    public static ActivityResult Next(string? outcome = null, string? message = null)
    {
        return new ActivityResult(ActivityResultKind.Continue, outcome, message, null, false);
    }

    public static ActivityResult Fail(string message)
    {
        return new ActivityResult(ActivityResultKind.Fail, null, message, null, false);
    }

    /// <summary>Waits for the task; when it completes, the step ends with the task's outcome.</summary>
    public static ActivityResult WaitFor(ProcessTaskData task, string? message = null)
    {
        return new ActivityResult(ActivityResultKind.Wait, null, message, task, false);
    }

    /// <summary>
    /// Waits for the task and, when it completes, executes the step again with
    /// <see cref="ActivityContext.ResumeOutcome"/> and <see cref="ActivityContext.ResumeValue"/> set, so the step
    /// can check what was entered.
    /// </summary>
    public static ActivityResult WaitForThenCheck(ProcessTaskData task, string? message = null)
    {
        return new ActivityResult(ActivityResultKind.Wait, null, message, task, true);
    }

    /// <summary>Waits until a time and then executes the step again (polling a signal or a status).</summary>
    public static ActivityResult CheckAgainAt(DateTimeOffset dueAtUtc, string title, string? message = null)
    {
        var timer = new ProcessTaskData(
            ProcessTaskKind.Timer,
            title,
            null,
            null,
            null,
            null,
            dueAtUtc,
            null,
            null,
            null,
            null,
            null,
            false);
        return new ActivityResult(ActivityResultKind.Wait, null, message, timer, true);
    }
}

/// <summary>A child process started by a subprocess step.</summary>
public sealed record SubprocessResult(
    string InstanceNumber,
    Guid? InstanceId,
    bool IsCompleted,
    IReadOnlyDictionary<string, object?> Outputs,
    string? FailureMessage);

/// <summary>Engine services an activity may use beyond its own settings.</summary>
public interface IProcessHost
{
    /// <summary>
    /// Starts the active version of another process with the inputs and runs it until it waits or ends. In a
    /// simulation the child runs in memory too.
    /// </summary>
    Task<SubprocessResult> StartSubprocessAsync(
        ActivityContext parentContext,
        string processCode,
        IReadOnlyDictionary<string, object?> inputs,
        CancellationToken cancellationToken);
}

/// <summary>Everything an activity sees while it executes one step.</summary>
public sealed class ActivityContext
{
    private static readonly Regex TemplatePart = new("\\{\\{(.+?)\\}\\}", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    public required ProcessNode Node { get; init; }
    public required ProcessGraph Graph { get; init; }
    /// <summary>The process variables; activities read and write them here.</summary>
    public required ExpressionScope Variables { get; init; }
    public required string InstanceNumber { get; init; }
    public Guid? InstanceId { get; init; }
    public required string ProcessCode { get; init; }
    public required string StartedBy { get; init; }
    /// <summary>The user (or system name) on whose behalf the step runs.</summary>
    public required string Actor { get; init; }
    public Guid? PlantId { get; init; }
    public string? BusinessKey { get; init; }
    public required DateTimeOffset Now { get; init; }
    /// <summary>True in the designer's simulation and debugger: activities must not change anything outside the process.</summary>
    public bool IsSimulation { get; init; }
    /// <summary>Simulation only: values the tester gave for steps (scans, inputs, approvals, results of external calls).</summary>
    public IReadOnlyDictionary<string, string> SimulatedValues { get; init; } = new Dictionary<string, string>();
    public int Attempt { get; init; }
    /// <summary>
    /// Set when the step runs again after it waited (<see cref="ActivityResult.WaitFor"/> with execute-again, or a
    /// timer): the outcome and the value of the task that completed.
    /// </summary>
    public string? ResumeOutcome { get; init; }
    public string? ResumeValue { get; init; }
    public bool IsResumed => ResumeOutcome is not null;
    public int SubprocessDepth { get; init; }
    public required IProcessHost Host { get; init; }
    public required IServiceProvider Services { get; init; }

    public string? Setting(string name) => Node.Setting(name);

    public string RequiredSetting(string name)
    {
        return Node.Setting(name) ?? throw new DomainException($"Setting '{name}' of step '{Node.Name}' is empty.");
    }

    /// <summary>Evaluates an expression over the process variables.</summary>
    public object? Evaluate(string expressionText)
    {
        return ExpressionEvaluator.Evaluate(expressionText, Variables);
    }

    /// <summary>Evaluates the expression setting; null when the setting is empty.</summary>
    public object? EvaluateSetting(string name)
    {
        var expressionText = Setting(name);
        return expressionText is null ? null : Evaluate(expressionText);
    }

    public bool IsSettingTrue(string name, bool defaultValue = false)
    {
        var text = Setting(name);
        return text is null ? defaultValue : string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
    }

    public decimal? NumberSetting(string name)
    {
        var text = Setting(name);
        if (text is null)
        {
            return null;
        }
        return ExpressionValues.TryNumber(text, out var number)
            ? number
            : throw new DomainException($"Setting '{name}' of step '{Node.Name}' must be a number.");
    }

    /// <summary>Replaces every <c>{{expression}}</c> in the text by the expression's value.</summary>
    public string Render(string? template)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }
        return TemplatePart.Replace(template, match => ExpressionValues.AsText(Evaluate(match.Groups[1].Value)));
    }

    public string RenderSetting(string name) => Render(Setting(name));

    /// <summary>The simulated value a tester gave for this step, if any.</summary>
    public string? SimulatedValue()
    {
        return SimulatedValues.TryGetValue(Node.Id, out var value) ? value : null;
    }

    /// <summary>Writes a variable, converted to its declared type when the process declares it.</summary>
    public void SetVariable(string name, object? value)
    {
        if (!ProcessVariables.IsValidName(name))
        {
            throw new DomainException($"'{name}' is not a valid variable name.");
        }
        var declared = Graph.Variables.FirstOrDefault(variable => string.Equals(variable.Name, name, StringComparison.OrdinalIgnoreCase));
        Variables.Set(name, declared is null ? value : ProcessVariables.Coerce(name, value, declared.Type));
    }

    public static string Describe(IReadOnlyDictionary<string, object?> values)
    {
        var builder = new StringBuilder();
        foreach (var (name, value) in values)
        {
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }
            builder.Append(name).Append('=').Append(ExpressionValues.AsText(value));
        }
        return builder.ToString();
    }
}

/// <summary>
/// Custom activity SDK: implement this interface in any assembly and register it with
/// <c>services.AddProcessActivity&lt;MyActivity&gt;()</c>. The activity appears in the designer's palette under its
/// category with its settings, can be validated, simulated and debugged like the built-in activities, and runs
/// inside the engine's transaction. An activity must not block for long: to wait, return
/// <see cref="ActivityResult.WaitFor"/> or <see cref="ActivityResult.CheckAgainAt"/>. In a simulation
/// (<see cref="ActivityContext.IsSimulation"/>) it must not change anything outside the process.
/// </summary>
public interface IProcessActivity
{
    ActivityDescriptor Descriptor { get; }

    /// <summary>Extra design checks beyond the required settings (for example a valid pattern).</summary>
    IEnumerable<string> Validate(ProcessNode node) => [];

    Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken);
}
