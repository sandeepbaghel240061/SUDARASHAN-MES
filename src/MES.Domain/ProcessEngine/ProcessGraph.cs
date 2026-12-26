using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Domain.Common;
using MES.Domain.ProcessEngine.Expressions;

namespace MES.Domain.ProcessEngine;

/// <summary>Keys of the built-in activity types. Custom activities use their own keys (for example "acme.label-print").</summary>
public static class ActivityTypes
{
    public const string Start = "start";
    public const string End = "end";
    /// <summary>Ends the whole process at once (every other path is dropped); the process counts as completed.</summary>
    public const string Stop = "stop";
    /// <summary>Ends the whole process at once as cancelled, with a reason.</summary>
    public const string Abandon = "abandon";
    /// <summary>Sends the path back to an earlier step (setting targetStepId).</summary>
    public const string GoBack = "go-back";
    public const string Operation = "operation";
    public const string MachineOperation = "machine-operation";
    public const string MaterialConsumption = "material-consumption";
    public const string MaterialVerification = "material-verification";
    public const string BarcodeScan = "barcode-scan";
    public const string QrScan = "qr-scan";
    public const string RfidScan = "rfid-scan";
    public const string OperatorAuthentication = "operator-authentication";
    public const string ProductValidation = "product-validation";
    public const string WorkOrderValidation = "work-order-validation";
    public const string QualityInspection = "quality-inspection";
    public const string PlcCommunication = "plc-communication";
    public const string MachineHandshake = "machine-handshake";
    public const string SqlQuery = "sql-query";
    public const string DatabaseOperation = "database-operation";
    public const string ApiRequest = "api-request";
    public const string CSharpScript = "csharp-script";
    public const string JavaScript = "javascript";
    public const string PythonService = "python-service";
    public const string Condition = "condition";
    public const string Decision = "decision";
    public const string Delay = "delay";
    public const string Timer = "timer";
    public const string Notification = "notification";
    public const string Approval = "approval";
    public const string Subprocess = "subprocess";
    public const string ParallelGateway = "parallel-gateway";
    public const string ExceptionHandler = "exception-handler";
    public const string SetVariables = "set-variables";
    public const string RuleEvaluation = "rule-evaluation";
    public const string WaitForEvent = "wait-for-event";
    public const string Loop = "loop";
    public const string UserInput = "user-input";
    /// <summary>A step type made by a developer (see MES.Domain.Custom): setting operationCode names it, settings arg.* give its values.</summary>
    public const string CustomOperation = "custom-operation";
}

/// <summary>A link from a step to something it needs or refers to (a resource, document, specification and so on).</summary>
public sealed class ProcessNodeLink
{
    /// <summary>Resource, Document, Specification, Characteristic, Component, Skill or Role.</summary>
    public string Kind { get; set; } = "Document";
    /// <summary>Code or name of the linked item.</summary>
    public string Code { get; set; } = string.Empty;
    public string? Note { get; set; }
}

/// <summary>A step on the process canvas.</summary>
public sealed class ProcessNode
{
    /// <summary>Unique within the graph, for example "n7".</summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>Activity type key (see <see cref="ActivityTypes"/>, or a custom activity key).</summary>
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    /// <summary>Position on the canvas in pixels.</summary>
    public int X { get; set; }
    public int Y { get; set; }
    /// <summary>Activity settings. Values are text; settings ending in "Expression" hold expressions.</summary>
    public Dictionary<string, string> Settings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>How often a failed step is tried again before the failure is handled.</summary>
    public int MaximumRetries { get; set; }
    /// <summary>Links to resources, documents, specifications, skills and roles (information for the designer and the operator).</summary>
    public List<ProcessNodeLink> Links { get; set; } = [];
    public int RetryDelaySeconds { get; set; } = 30;

    public string? Setting(string name)
    {
        return Settings.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    }
}

/// <summary>A connection between two steps.</summary>
public sealed class ProcessEdge
{
    public string Id { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    /// <summary>Only for decisions: the branch is taken when this expression is true (checked in <see cref="Order"/>).</summary>
    public string? Condition { get; set; }
    /// <summary>
    /// Only follow this connection when the step ended with this outcome, for example "true" / "false" after a
    /// condition, "approved" / "rejected" after an approval, "ok" / "nok" after a validation. Empty: any outcome.
    /// </summary>
    public string? Outcome { get; set; }
    /// <summary>The branch a decision takes when no condition is true.</summary>
    public bool IsDefault { get; set; }
    /// <summary>Taken when the step fails (after its retries): the error path.</summary>
    public bool IsErrorPath { get; set; }
    public int Order { get; set; }
    public string? Label { get; set; }
}

/// <summary>A variable of the process.</summary>
public sealed class ProcessVariableDefinition
{
    public string Name { get; set; } = string.Empty;
    public ProcessVariableType Type { get; set; } = ProcessVariableType.Text;
    public ProcessVariableDirection Direction { get; set; } = ProcessVariableDirection.Local;
    /// <summary>Starting value written as text (numbers with a dot, dates in ISO 8601, true/false).</summary>
    public string? DefaultValue { get; set; }
    public bool IsRequired { get; set; }
    public string? Description { get; set; }
}

/// <summary>
/// A saved test of a process design: the inputs and the answers of the tester at steps, and what must be true when
/// the run ends. Test cases are stored inside the design, so they are versioned and frozen with it. A release is
/// refused while a test case fails.
/// </summary>
public sealed class ProcessTestCase
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>Input variables as text.</summary>
    public Dictionary<string, string> Inputs { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The answers of the tester at steps, by step id (same meaning as in a simulation).</summary>
    public Dictionary<string, string> StepValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The status the run must end with: Completed, Failed or Cancelled.</summary>
    public string ExpectedStatus { get; set; } = "Completed";
    /// <summary>Variables that must have these values (as text) at the end.</summary>
    public Dictionary<string, string> ExpectedVariables { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Step ids that must have run.</summary>
    public List<string> ExpectedStepsVisited { get; set; } = [];
    /// <summary>Step ids that must not have run.</summary>
    public List<string> ExpectedStepsNotVisited { get; set; } = [];
}

public enum GraphIssueSeverity
{
    Error = 1,
    Warning = 2,
}

/// <summary>A problem found by <see cref="ProcessGraph.Validate"/>; errors prevent deployment.</summary>
public sealed record GraphIssue(GraphIssueSeverity Severity, string? NodeId, string Message);

/// <summary>
/// The design of a process: its steps (nodes), the connections between them (edges) and its variables. It is
/// stored as JSON in the process version and is frozen once the version is released.
/// </summary>
/// <summary>How far the design of a process has come. Kept inside the design, so it needs no database change.</summary>
public enum ProcessDesignStatus
{
    DesignInProgress = 0,
    Prototype = 1,
    DevelopmentInProgress = 2,
    OnHold = 3
}

public sealed class ProcessGraph
{
    public const int MaximumNodes = 500;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    public ProcessDesignStatus DesignStatus { get; set; } = ProcessDesignStatus.DesignInProgress;
    /// <summary>User who protected the design: nobody else can change it until it is unprotected (empty = not protected).</summary>
    public string? ProtectedBy { get; set; }
    public List<ProcessNode> Nodes { get; set; } = [];
    public List<ProcessEdge> Edges { get; set; } = [];
    public List<ProcessVariableDefinition> Variables { get; set; } = [];
    /// <summary>Saved tests of the design (see <see cref="ProcessTestCase"/>).</summary>
    public List<ProcessTestCase> TestCases { get; set; } = [];

    public static ProcessGraph Empty()
    {
        var graph = new ProcessGraph();
        graph.Nodes.Add(new ProcessNode { Id = "start", Type = ActivityTypes.Start, Name = "Start", X = 60, Y = 160 });
        graph.Nodes.Add(new ProcessNode { Id = "end", Type = ActivityTypes.End, Name = "End", X = 520, Y = 160 });
        graph.Edges.Add(new ProcessEdge { Id = "e1", From = "start", To = "end" });
        return graph;
    }

    public static ProcessGraph FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty();
        }
        try
        {
            var graph = JsonSerializer.Deserialize<ProcessGraph>(json, SerializerOptions) ?? Empty();
            graph.Nodes ??= [];
            graph.Edges ??= [];
            graph.Variables ??= [];
            graph.TestCases ??= [];
            foreach (var testCase in graph.TestCases)
            {
                testCase.Inputs = new Dictionary<string, string>(testCase.Inputs ?? [], StringComparer.OrdinalIgnoreCase);
                testCase.StepValues = new Dictionary<string, string>(testCase.StepValues ?? [], StringComparer.OrdinalIgnoreCase);
                testCase.ExpectedVariables = new Dictionary<string, string>(testCase.ExpectedVariables ?? [], StringComparer.OrdinalIgnoreCase);
                testCase.ExpectedStepsVisited ??= [];
                testCase.ExpectedStepsNotVisited ??= [];
            }
            foreach (var node in graph.Nodes)
            {
                node.Settings = new Dictionary<string, string>(node.Settings ?? [], StringComparer.OrdinalIgnoreCase);
            }
            return graph;
        }
        catch (JsonException exception)
        {
            throw new DomainException($"The process design is not valid JSON: {exception.Message}");
        }
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, SerializerOptions);
    }

    public ProcessNode? FindNode(string nodeId)
    {
        return Nodes.FirstOrDefault(node => node.Id == nodeId);
    }

    public ProcessNode GetNode(string nodeId)
    {
        return FindNode(nodeId) ?? throw new DomainException($"Step '{nodeId}' does not exist in the process.");
    }

    public ProcessNode StartNode()
    {
        return Nodes.FirstOrDefault(node => node.Type == ActivityTypes.Start)
            ?? throw new DomainException("The process has no start step.");
    }

    public IReadOnlyList<ProcessEdge> Outgoing(string nodeId)
    {
        return Edges
            .Where(edge => edge.From == nodeId)
            .OrderBy(edge => edge.Order)
            .ThenBy(edge => edge.Id, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<ProcessEdge> Incoming(string nodeId)
    {
        return Edges.Where(edge => edge.To == nodeId).ToList();
    }

    /// <summary>The first exception handler step of the process, which takes over failures without an error path.</summary>
    public ProcessNode? ExceptionHandlerNode()
    {
        return Nodes.FirstOrDefault(node => node.Type == ActivityTypes.ExceptionHandler);
    }

    /// <summary>
    /// Checks the structure: exactly one start, at least one end, unique ids, connections between existing steps,
    /// every step reachable from the start, valid expressions, decisions with a default branch, known activity
    /// types and their required settings (through <paramref name="activityRules"/>).
    /// </summary>
    public IReadOnlyList<GraphIssue> Validate(IActivityRules activityRules)
    {
        var issues = new List<GraphIssue>();
        ValidateNodes(activityRules, issues);
        ValidateEdges(issues);
        ValidateVariables(issues);
        ValidateTestCases(issues);
        if (issues.Any(issue => issue.Severity == GraphIssueSeverity.Error))
        {
            return issues;
        }
        ValidateFlow(issues);
        return issues;
    }

    private void ValidateNodes(IActivityRules activityRules, List<GraphIssue> issues)
    {
        if (Nodes.Count > MaximumNodes)
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"A process can have at most {MaximumNodes} steps."));
        }
        var startCount = Nodes.Count(node => node.Type == ActivityTypes.Start);
        if (startCount != 1)
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"A process needs exactly one start step (found {startCount})."));
        }
        if (!Nodes.Any(node => IsTerminal(node.Type)))
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, "A process needs at least one end step (End, Stop or Abandon)."));
        }
        if (Nodes.Count(node => node.Type == ActivityTypes.ExceptionHandler) > 1)
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, "A process can have only one exception handler step."));
        }
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in Nodes)
        {
            if (string.IsNullOrWhiteSpace(node.Id) || node.Id.Length > 50)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, "Every step needs an id of 1 to 50 characters."));
                continue;
            }
            if (!seenIds.Add(node.Id))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Step id '{node.Id}' is used twice."));
            }
            if (string.IsNullOrWhiteSpace(node.Name))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Warning, node.Id, "The step has no name."));
            }
            if (node.MaximumRetries is < 0 or > 10)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "Retries must be between 0 and 10."));
            }
            if (node.RetryDelaySeconds is < 0 or > 86400)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "The retry delay must be between 0 and 86400 seconds."));
            }
            foreach (var problem in activityRules.Problems(node))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"{DisplayName(node)}: {problem}"));
            }
            foreach (var (settingName, settingValue) in node.Settings)
            {
                if (settingName.EndsWith("Expression", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(settingValue)
                    && ExpressionParser.SyntaxError(settingValue) is { } syntaxError)
                {
                    issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"{DisplayName(node)}, {settingName}: {syntaxError}"));
                }
            }
        }
    }

    private void ValidateEdges(List<GraphIssue> issues)
    {
        var nodeIds = Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in Edges)
        {
            if (string.IsNullOrWhiteSpace(edge.Id) || !edgeIds.Add(edge.Id))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Connection id '{edge.Id}' is missing or used twice."));
            }
            if (!nodeIds.Contains(edge.From) || !nodeIds.Contains(edge.To))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Connection '{edge.Id}' links a step that does not exist."));
                continue;
            }
            if (edge.From == edge.To)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, edge.From, "A step cannot connect to itself; use a loop step."));
            }
            if (!string.IsNullOrWhiteSpace(edge.Condition) && ExpressionParser.SyntaxError(edge.Condition) is { } syntaxError)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, edge.From, $"Branch condition '{edge.Condition}': {syntaxError}"));
            }
        }
        foreach (var node in Nodes)
        {
            var outgoing = Outgoing(node.Id);
            var incoming = Incoming(node.Id);
            switch (node.Type)
            {
                case ActivityTypes.Start:
                    if (incoming.Count > 0)
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "Nothing can lead into the start step."));
                    }
                    break;
                case ActivityTypes.End:
                case ActivityTypes.Stop:
                case ActivityTypes.Abandon:
                    if (outgoing.Count > 0)
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "An end step cannot lead anywhere."));
                    }
                    continue;
                case ActivityTypes.GoBack:
                {
                    if (outgoing.Count > 0)
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "A go-back step cannot lead anywhere; it returns to its target step."));
                    }
                    var targetId = node.Setting("targetStepId");
                    if (targetId is null || !nodeIds.Contains(targetId))
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Go-back step '{node.Name}' needs a target step that exists."));
                    }
                    else if (targetId == node.Id)
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, "A go-back step cannot return to itself."));
                    }
                    continue;
                }
                case ActivityTypes.ExceptionHandler:
                    if (incoming.Any(edge => !edge.IsErrorPath))
                    {
                        issues.Add(new GraphIssue(
                            GraphIssueSeverity.Warning,
                            node.Id,
                            "Normal connections into the exception handler run it like any other step."));
                    }
                    break;
                case ActivityTypes.Decision:
                {
                    var branches = outgoing.Where(edge => !edge.IsErrorPath).ToList();
                    if (branches.Count(edge => edge.IsDefault) != 1)
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Decision '{node.Name}' needs exactly one default branch."));
                    }
                    if (branches.Any(edge => !edge.IsDefault && string.IsNullOrWhiteSpace(edge.Condition)))
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Every non-default branch of decision '{node.Name}' needs a condition."));
                    }
                    break;
                }
                case ActivityTypes.Loop:
                {
                    var outcomes = outgoing.Select(edge => edge.Outcome).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (!outcomes.Contains("repeat") || !outcomes.Contains("done"))
                    {
                        issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Loop '{node.Name}' needs a 'repeat' and a 'done' connection."));
                    }
                    break;
                }
            }
            if (outgoing.All(edge => edge.IsErrorPath))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Step '{DisplayName(node)}' does not lead anywhere."));
            }
            if (node.Type != ActivityTypes.ParallelGateway
                && node.Type != ActivityTypes.Decision
                && outgoing.Count(edge => !edge.IsErrorPath && string.IsNullOrWhiteSpace(edge.Outcome)) > 1)
            {
                issues.Add(new GraphIssue(
                    GraphIssueSeverity.Error,
                    node.Id,
                    $"Step '{DisplayName(node)}' has several connections without an outcome; use a parallel gateway to split."));
            }
        }
    }

    /// <summary>Steps that end the path (End) or the whole process (Stop, Abandon).</summary>
    public static bool IsTerminal(string type)
    {
        return type is ActivityTypes.End or ActivityTypes.Stop or ActivityTypes.Abandon;
    }

    private void ValidateTestCases(List<GraphIssue> issues)
    {
        var seenTestCaseIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var testCase in TestCases)
        {
            var label = string.IsNullOrWhiteSpace(testCase.Name) ? testCase.Id : testCase.Name;
            if (string.IsNullOrWhiteSpace(testCase.Id) || !seenTestCaseIds.Add(testCase.Id))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Test case '{label}' needs its own id."));
            }
            foreach (var inputName in testCase.Inputs.Keys)
            {
                if (!Variables.Any(variable => string.Equals(variable.Name, inputName, StringComparison.OrdinalIgnoreCase)))
                {
                    issues.Add(new GraphIssue(GraphIssueSeverity.Warning, null, $"Test case '{label}' gives input '{inputName}', which is not a variable of the process."));
                }
            }
            var referencedStepIds = testCase.StepValues.Keys
                .Concat(testCase.ExpectedStepsVisited)
                .Concat(testCase.ExpectedStepsNotVisited);
            foreach (var stepId in referencedStepIds)
            {
                if (FindNode(stepId) is null)
                {
                    issues.Add(new GraphIssue(GraphIssueSeverity.Warning, null, $"Test case '{label}' refers to step '{stepId}', which does not exist."));
                }
            }
        }
    }

    private void ValidateVariables(List<GraphIssue> issues)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var variable in Variables)
        {
            if (!ProcessVariables.IsValidName(variable.Name))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Variable name '{variable.Name}' is invalid (letters, digits, '_' and '.', starting with a letter)."));
                continue;
            }
            if (ProcessVariables.IsReserved(variable.Name))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Variable name '{variable.Name}' is reserved."));
            }
            if (!names.Add(variable.Name))
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"Variable '{variable.Name}' is defined twice."));
            }
            if (variable.DefaultValue is { Length: > 0 } defaultValue && ProcessVariables.TryConvert(defaultValue, variable.Type, out _) is false)
            {
                issues.Add(new GraphIssue(GraphIssueSeverity.Error, null, $"The default value of '{variable.Name}' is not a {variable.Type}."));
            }
        }
    }

    private void ValidateFlow(List<GraphIssue> issues)
    {
        var start = StartNode();
        var reachable = new HashSet<string>(StringComparer.Ordinal) { start.Id };
        var exceptionHandler = ExceptionHandlerNode();
        if (exceptionHandler is not null)
        {
            reachable.Add(exceptionHandler.Id);
        }
        var queue = new Queue<string>(reachable);
        while (queue.Count > 0)
        {
            var nodeId = queue.Dequeue();
            foreach (var edge in Outgoing(nodeId))
            {
                if (reachable.Add(edge.To))
                {
                    queue.Enqueue(edge.To);
                }
            }
        }
        foreach (var node in Nodes.Where(node => !reachable.Contains(node.Id)))
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"Step '{DisplayName(node)}' cannot be reached from the start."));
        }
        var canReachEnd = Nodes
            .Where(node => IsTerminal(node.Type))
            .Select(node => node.Id)
            .ToHashSet(StringComparer.Ordinal);
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var edge in Edges)
            {
                if (canReachEnd.Contains(edge.To) && canReachEnd.Add(edge.From))
                {
                    changed = true;
                }
            }
            // A go-back step continues at its target step.
            foreach (var goBack in Nodes.Where(node => node.Type == ActivityTypes.GoBack))
            {
                var targetId = goBack.Setting("targetStepId");
                if (targetId is not null && canReachEnd.Contains(targetId) && canReachEnd.Add(goBack.Id))
                {
                    changed = true;
                }
            }
        }
        foreach (var node in Nodes.Where(node => !canReachEnd.Contains(node.Id)))
        {
            issues.Add(new GraphIssue(GraphIssueSeverity.Error, node.Id, $"No path leads from step '{DisplayName(node)}' to an end step."));
        }
    }

    private static string DisplayName(ProcessNode node)
    {
        return string.IsNullOrWhiteSpace(node.Name) ? node.Id : node.Name;
    }
}

/// <summary>Checks the activity-specific part of a step (known type, required settings). Implemented by the activity library.</summary>
public interface IActivityRules
{
    IReadOnlyList<string> Problems(ProcessNode node);
}
