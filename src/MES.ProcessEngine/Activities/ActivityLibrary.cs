using MES.Domain.ProcessEngine;

namespace MES.ProcessEngine.Activities;

/// <summary>Palette categories.</summary>
public static class ActivityCategories
{
    public const string Flow = "Flow control";
    public const string People = "People and scanning";
    public const string Manufacturing = "Manufacturing";
    public const string Machines = "Machines and PLC";
    public const string Data = "Data and integration";
    public const string Notifications = "Notifications and rules";
    public const string Custom = "Custom activities";
}

/// <summary>
/// The activity library: every activity the designer offers, the built-in ones, the custom activities registered
/// through the SDK, the flow elements the engine itself executes (start, end, decision, parallel gateway, loop,
/// exception handler) and the activities that are listed but not executable yet. It also checks each step of a
/// design (known type, executable, required settings).
/// </summary>
public sealed class ActivityLibrary : IActivityRules
{
    private readonly Dictionary<string, IProcessActivity> executableActivities;
    private readonly Dictionary<string, ActivityDescriptor> descriptors;

    public ActivityLibrary(IEnumerable<IProcessActivity> activities)
    {
        executableActivities = new Dictionary<string, IProcessActivity>(StringComparer.OrdinalIgnoreCase);
        descriptors = new Dictionary<string, ActivityDescriptor>(StringComparer.OrdinalIgnoreCase);
        foreach (var descriptor in EngineElements().Concat(NotExecutableActivities()))
        {
            descriptors[descriptor.Type] = descriptor;
        }
        foreach (var activity in activities)
        {
            var descriptor = activity.Descriptor;
            if (EngineElementTypes.Contains(descriptor.Type))
            {
                throw new InvalidOperationException($"Activity type '{descriptor.Type}' is reserved for the engine.");
            }
            executableActivities[descriptor.Type] = activity;
            descriptors[descriptor.Type] = descriptor;
        }
    }

    /// <summary>Flow elements executed by the engine itself.</summary>
    public static readonly IReadOnlySet<string> EngineElementTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ActivityTypes.Start,
        ActivityTypes.End,
        ActivityTypes.Stop,
        ActivityTypes.Abandon,
        ActivityTypes.GoBack,
        ActivityTypes.Decision,
        ActivityTypes.ParallelGateway,
        ActivityTypes.Loop,
        ActivityTypes.ExceptionHandler,
    };

    public IReadOnlyList<ActivityDescriptor> Descriptors => descriptors.Values
        .OrderBy(descriptor => descriptor.Category, StringComparer.Ordinal)
        .ThenBy(descriptor => descriptor.DisplayName, StringComparer.Ordinal)
        .ToList();

    public ActivityDescriptor? FindDescriptor(string type)
    {
        return descriptors.TryGetValue(type, out var descriptor) ? descriptor : null;
    }

    public IProcessActivity? FindActivity(string type)
    {
        return executableActivities.TryGetValue(type, out var activity) ? activity : null;
    }

    public IReadOnlyList<string> Problems(ProcessNode node)
    {
        var problems = new List<string>();
        var descriptor = FindDescriptor(node.Type);
        if (descriptor is null)
        {
            problems.Add($"activity type '{node.Type}' is not installed.");
            return problems;
        }
        if (!descriptor.IsExecutable)
        {
            problems.Add($"{descriptor.DisplayName} cannot run yet: {descriptor.NotExecutableReason}");
        }
        foreach (var setting in descriptor.Settings.Where(setting => setting.IsRequired))
        {
            if (node.Setting(setting.Name) is null)
            {
                problems.Add($"'{setting.Label}' is required.");
            }
        }
        foreach (var setting in descriptor.Settings.Where(setting => setting.Kind == ActivitySettingKind.Choice && setting.Choices is not null))
        {
            var value = node.Setting(setting.Name);
            if (value is not null && !setting.Choices!.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                problems.Add($"'{setting.Label}' must be one of {string.Join(", ", setting.Choices!)}.");
            }
        }
        foreach (var setting in descriptor.Settings.Where(setting => setting.Kind == ActivitySettingKind.Variable))
        {
            var variableName = node.Setting(setting.Name);
            if (variableName is not null && (!ProcessVariables.IsValidName(variableName) || ProcessVariables.IsReserved(variableName)))
            {
                problems.Add($"'{setting.Label}': '{variableName}' is not a variable name that can be written.");
            }
        }
        if (FindActivity(node.Type) is { } activity)
        {
            problems.AddRange(activity.Validate(node));
        }
        return problems;
    }

    private static IEnumerable<ActivityDescriptor> EngineElements()
    {
        yield return new ActivityDescriptor(
            ActivityTypes.Start,
            "Start",
            ActivityCategories.Flow,
            "Where the process begins. Exactly one per process.",
            "play",
            [],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.End,
            "End",
            ActivityCategories.Flow,
            "Ends the path. The process completes when no path is left.",
            "stop",
            [],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.Stop,
            "Stop",
            ActivityCategories.Flow,
            "Ends the whole process at once. Every other running path and its open tasks are dropped. The process counts as completed.",
            "stop",
            [],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.Abandon,
            "Abandon",
            ActivityCategories.Flow,
            "Ends the whole process at once as cancelled, with a reason. Open tasks are cancelled.",
            "stop",
            [
                new ActivitySettingInfo("reason", "Reason", ActivitySettingKind.Text, false, "Shown as the cancel reason, for example: Customer cancelled the order"),
            ],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.GoBack,
            "Go back",
            ActivityCategories.Flow,
            "Sends this path back to an earlier step, for example to repeat an inspection after a rework. Use a decision before it to avoid an endless loop.",
            "back",
            [
                new ActivitySettingInfo("targetStepId", "Go back to step", ActivitySettingKind.Step, true, "The step that runs next"),
            ],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.Decision,
            "Decision",
            ActivityCategories.Flow,
            "Takes the first connection whose condition is true (in order), otherwise the default connection.",
            "split",
            [],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.ParallelGateway,
            "Parallel gateway",
            ActivityCategories.Flow,
            "With several outgoing connections: runs them in parallel. With several incoming connections: waits until all have arrived (join).",
            "parallel",
            [],
            []);
        yield return new ActivityDescriptor(
            ActivityTypes.Loop,
            "Loop",
            ActivityCategories.Flow,
            "Repeats while the condition is true, at most the maximum number of times: outcome 'repeat' or 'done'. The count is in process.loopCount.",
            "loop",
            [
                new ActivitySettingInfo("whileExpression", "Repeat while", ActivitySettingKind.Expression, true, "For example: attempt < 3 and not passed"),
                new ActivitySettingInfo("maximumIterations", "Maximum repetitions", ActivitySettingKind.Number, false, "Safety limit, default 100", DefaultValue: "100"),
            ],
            ["repeat", "done"]);
        yield return new ActivityDescriptor(
            ActivityTypes.ExceptionHandler,
            "Exception handler",
            ActivityCategories.Flow,
            "Takes over when a step fails and has no error path. error.message, error.step and error.activity hold the failure.",
            "shield",
            [],
            []);
    }

    private static IEnumerable<ActivityDescriptor> NotExecutableActivities()
    {
        const string ScriptReason = "free code needs an isolated sandbox, which is planned. Use 'Set variables' (expressions) or a custom activity from the SDK.";
        yield return new ActivityDescriptor(
            ActivityTypes.SqlQuery,
            "SQL query",
            ActivityCategories.Data,
            "Runs a SQL query against a reporting connection.",
            "database",
            [],
            [],
            false,
            "direct SQL from processes is planned together with read-only reporting connections (Phase 10).");
        yield return new ActivityDescriptor(
            ActivityTypes.DatabaseOperation,
            "Database operation",
            ActivityCategories.Data,
            "Writes to database tables.",
            "database",
            [],
            [],
            false,
            "writing tables directly would bypass the business rules and the audit trail; use the manufacturing activities or a custom activity.");
        yield return new ActivityDescriptor(ActivityTypes.CSharpScript, "C# script", ActivityCategories.Data, "Runs C# code.", "code", [], [], false, ScriptReason);
        yield return new ActivityDescriptor(ActivityTypes.JavaScript, "JavaScript", ActivityCategories.Data, "Runs JavaScript code.", "code", [], [], false, ScriptReason);
        yield return new ActivityDescriptor(
            ActivityTypes.PythonService,
            "Python service",
            ActivityCategories.Data,
            "Calls a Python AI/ML microservice.",
            "code",
            [],
            [],
            false,
            "the Python service host is planned (Phase 10). Call a service over HTTP with the API request activity.");
    }
}
