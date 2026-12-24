using System.Globalization;
using System.Text;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Activities;

namespace MES.ProcessEngine;

/// <summary>Writes the documentation of a process design as Markdown, for work instructions, audits and reviews.</summary>
internal static class ProcessDocumentation
{
    public static string Build(
        ProcessDefinition definition,
        ProcessDefinitionVersion version,
        ProcessGraph graph,
        ActivityLibrary library)
    {
        var document = new StringBuilder();
        document.AppendLine($"# {definition.Name} ({definition.Code})");
        document.AppendLine();
        document.AppendLine($"- Version: {version.VersionNumber} ({version.Status})");
        document.AppendLine($"- Category: {definition.Category ?? "none"}");
        document.AppendLine($"- Last edited by: {version.LastEditedBy}");
        if (version.ReleasedAtUtc is { } releasedAtUtc)
        {
            document.AppendLine($"- Released: {releasedAtUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC by {version.ReleasedBy}");
        }
        if (!string.IsNullOrWhiteSpace(definition.Description))
        {
            document.AppendLine();
            document.AppendLine(definition.Description);
        }

        AppendVariables(document, graph);
        AppendSteps(document, graph, library);
        AppendTestCases(document, graph);
        return document.ToString();
    }

    private static void AppendVariables(StringBuilder document, ProcessGraph graph)
    {
        if (graph.Variables.Count == 0)
        {
            return;
        }
        document.AppendLine();
        document.AppendLine("## Variables");
        document.AppendLine();
        document.AppendLine("| Name | Type | Direction | Default | Required | Description |");
        document.AppendLine("|---|---|---|---|---|---|");
        foreach (var variable in graph.Variables)
        {
            document.AppendLine(
                $"| {variable.Name} | {variable.Type} | {variable.Direction} | {Cell(variable.DefaultValue)} | {(variable.IsRequired ? "yes" : "no")} | {Cell(variable.Description)} |");
        }
    }

    private static void AppendSteps(StringBuilder document, ProcessGraph graph, ActivityLibrary library)
    {
        document.AppendLine();
        document.AppendLine("## Steps in flow order");
        var orderedNodes = FlowOrder(graph);
        var stepNumber = 0;
        foreach (var node in orderedNodes)
        {
            stepNumber++;
            var displayName = library.FindDescriptor(node.Type)?.DisplayName ?? node.Type;
            document.AppendLine();
            document.AppendLine($"### {stepNumber}. {(string.IsNullOrWhiteSpace(node.Name) ? node.Id : node.Name)}");
            document.AppendLine();
            document.AppendLine($"- Activity: {displayName} (id `{node.Id}`)");
            if (node.MaximumRetries > 0)
            {
                document.AppendLine($"- Retries: {node.MaximumRetries}, every {node.RetryDelaySeconds} seconds");
            }
            foreach (var (settingName, settingValue) in node.Settings.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrWhiteSpace(settingValue))
                {
                    document.AppendLine($"- {settingName}: `{settingValue.Replace("\r", string.Empty).Replace('\n', ' ')}`");
                }
            }
            foreach (var edge in graph.Outgoing(node.Id))
            {
                var targetName = graph.FindNode(edge.To)?.Name ?? edge.To;
                var conditionText = DescribeEdge(edge);
                document.AppendLine($"- Next: {targetName}{conditionText}");
            }
        }
    }

    private static string DescribeEdge(ProcessEdge edge)
    {
        var parts = new List<string>();
        if (edge.IsErrorPath)
        {
            parts.Add("when the step fails");
        }
        if (!string.IsNullOrWhiteSpace(edge.Outcome))
        {
            parts.Add($"when the outcome is {edge.Outcome}");
        }
        if (!string.IsNullOrWhiteSpace(edge.Condition))
        {
            parts.Add($"when `{edge.Condition}`");
        }
        if (edge.IsDefault)
        {
            parts.Add("otherwise (default)");
        }
        return parts.Count == 0 ? string.Empty : " (" + string.Join(", ", parts) + ")";
    }

    private static void AppendTestCases(StringBuilder document, ProcessGraph graph)
    {
        if (graph.TestCases.Count == 0)
        {
            return;
        }
        document.AppendLine();
        document.AppendLine("## Test cases");
        foreach (var testCase in graph.TestCases)
        {
            document.AppendLine();
            document.AppendLine($"### {testCase.Name}");
            if (!string.IsNullOrWhiteSpace(testCase.Description))
            {
                document.AppendLine(testCase.Description);
            }
            document.AppendLine($"- Expected status: {testCase.ExpectedStatus}");
            foreach (var (variableName, expectedValue) in testCase.ExpectedVariables)
            {
                document.AppendLine($"- Expects {variableName} = `{expectedValue}`");
            }
            if (testCase.ExpectedStepsVisited.Count > 0)
            {
                document.AppendLine($"- Must run: {string.Join(", ", testCase.ExpectedStepsVisited)}");
            }
            if (testCase.ExpectedStepsNotVisited.Count > 0)
            {
                document.AppendLine($"- Must not run: {string.Join(", ", testCase.ExpectedStepsNotVisited)}");
            }
        }
    }

    /// <summary>Steps in the order a person follows the connections from the start; steps that cannot be reached come last.</summary>
    private static List<ProcessNode> FlowOrder(ProcessGraph graph)
    {
        var ordered = new List<ProcessNode>();
        var visitedIds = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        var startNode = graph.Nodes.FirstOrDefault(node => node.Type == ActivityTypes.Start);
        if (startNode is not null)
        {
            queue.Enqueue(startNode.Id);
            visitedIds.Add(startNode.Id);
        }
        while (queue.Count > 0)
        {
            var node = graph.FindNode(queue.Dequeue());
            if (node is null)
            {
                continue;
            }
            ordered.Add(node);
            foreach (var edge in graph.Outgoing(node.Id))
            {
                if (visitedIds.Add(edge.To))
                {
                    queue.Enqueue(edge.To);
                }
            }
        }
        ordered.AddRange(graph.Nodes.Where(node => !visitedIds.Contains(node.Id)));
        return ordered;
    }

    private static string Cell(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? string.Empty : text.Replace("|", "\\|").Replace('\n', ' ');
    }
}
