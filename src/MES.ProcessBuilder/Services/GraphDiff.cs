using MES.Domain.ProcessEngine;

namespace MES.ProcessBuilder.Services;

/// <summary>One difference between two versions of a process design.</summary>
public sealed record GraphDifference(string Kind, string? NodeId, string Description);

/// <summary>Compares two process designs step by step and connection by connection (a visual-diff helper).</summary>
public static class GraphDiff
{
    public const string Added = "Added";
    public const string Removed = "Removed";
    public const string Changed = "Changed";

    public static List<GraphDifference> Compare(ProcessGraph older, ProcessGraph newer)
    {
        var differences = new List<GraphDifference>();

        foreach (var node in newer.Nodes.Where(node => older.FindNode(node.Id) is null))
        {
            differences.Add(new GraphDifference(Added, node.Id, $"Step {node.Name} ({node.Type}) was added."));
        }
        foreach (var node in older.Nodes.Where(node => newer.FindNode(node.Id) is null))
        {
            differences.Add(new GraphDifference(Removed, node.Id, $"Step {node.Name} ({node.Type}) was removed."));
        }
        foreach (var newerNode in newer.Nodes)
        {
            var olderNode = older.FindNode(newerNode.Id);
            if (olderNode is null)
            {
                continue;
            }
            foreach (var description in DescribeNodeChanges(olderNode, newerNode))
            {
                differences.Add(new GraphDifference(Changed, newerNode.Id, description));
            }
        }

        var olderEdges = older.Edges.ToDictionary(edge => edge.Id);
        var newerEdges = newer.Edges.ToDictionary(edge => edge.Id);
        foreach (var edge in newer.Edges.Where(edge => !olderEdges.ContainsKey(edge.Id)))
        {
            differences.Add(new GraphDifference(Added, edge.To, $"Connection {NameOf(newer, edge.From)} → {NameOf(newer, edge.To)} was added."));
        }
        foreach (var edge in older.Edges.Where(edge => !newerEdges.ContainsKey(edge.Id)))
        {
            differences.Add(new GraphDifference(Removed, edge.To, $"Connection {NameOf(older, edge.From)} → {NameOf(older, edge.To)} was removed."));
        }
        foreach (var edge in newer.Edges.Where(edge => olderEdges.ContainsKey(edge.Id)))
        {
            var before = olderEdges[edge.Id];
            if (before.From != edge.From || before.To != edge.To || before.Condition != edge.Condition
                || before.Outcome != edge.Outcome || before.IsDefault != edge.IsDefault || before.IsErrorPath != edge.IsErrorPath)
            {
                differences.Add(new GraphDifference(Changed, edge.To, $"Connection {NameOf(newer, edge.From)} → {NameOf(newer, edge.To)} changed (condition, outcome or target)."));
            }
        }

        var olderVariables = older.Variables.ToDictionary(variable => variable.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var variable in newer.Variables)
        {
            if (!olderVariables.TryGetValue(variable.Name, out var before))
            {
                differences.Add(new GraphDifference(Added, null, $"Variable {variable.Name} was added."));
            }
            else if (before.Type != variable.Type || before.Direction != variable.Direction || before.DefaultValue != variable.DefaultValue)
            {
                differences.Add(new GraphDifference(Changed, null, $"Variable {variable.Name} changed (type, direction or default)."));
            }
        }
        foreach (var variable in older.Variables.Where(variable => !newer.Variables.Any(other => string.Equals(other.Name, variable.Name, StringComparison.OrdinalIgnoreCase))))
        {
            differences.Add(new GraphDifference(Removed, null, $"Variable {variable.Name} was removed."));
        }
        return differences;
    }

    private static IEnumerable<string> DescribeNodeChanges(ProcessNode before, ProcessNode after)
    {
        if (before.Name != after.Name)
        {
            yield return $"Step {before.Name} was renamed to {after.Name}.";
        }
        if (before.Type != after.Type)
        {
            yield return $"Step {after.Name} changed its type from {before.Type} to {after.Type}.";
        }
        if (before.MaximumRetries != after.MaximumRetries || before.RetryDelaySeconds != after.RetryDelaySeconds)
        {
            yield return $"Step {after.Name}: retry settings changed.";
        }
        var settingNames = before.Settings.Keys.Union(after.Settings.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var settingName in settingNames.OrderBy(name => name))
        {
            before.Settings.TryGetValue(settingName, out var oldValue);
            after.Settings.TryGetValue(settingName, out var newValue);
            if (!string.Equals(oldValue ?? string.Empty, newValue ?? string.Empty, StringComparison.Ordinal))
            {
                yield return $"Step {after.Name}: setting {settingName} changed from '{Short(oldValue)}' to '{Short(newValue)}'.";
            }
        }
    }

    private static string NameOf(ProcessGraph graph, string nodeId)
    {
        return graph.FindNode(nodeId)?.Name ?? nodeId;
    }

    private static string Short(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "empty";
        }
        return value.Length <= 40 ? value : value[..39] + "…";
    }
}
