using System.Text.Json;
using MES.Domain.ProcessEngine;

namespace MES.ProcessBuilder.Services;

/// <summary>
/// Merges the edits of two people who work on the same draft. It is a three-way merge per element (step, connection,
/// variable): the last state both sides knew is the base. An element changed on one side only takes that change; when
/// both sides changed the same element, the local version wins.
/// </summary>
public static class GraphMerge
{
    public sealed record MergeResult(ProcessGraph Graph, int Conflicts);

    public static MergeResult Merge(ProcessGraph baseGraph, ProcessGraph local, ProcessGraph remote)
    {
        var conflicts = 0;
        var nodes = MergeList(baseGraph.Nodes, local.Nodes, remote.Nodes, node => node.Id, ref conflicts);
        var edges = MergeList(baseGraph.Edges, local.Edges, remote.Edges, edge => edge.Id, ref conflicts);
        var variables = MergeList(baseGraph.Variables, local.Variables, remote.Variables, variable => variable.Name, ref conflicts);

        // A connection must not point to a step that the other person deleted.
        var nodeIds = nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        edges = edges.Where(edge => nodeIds.Contains(edge.From) && nodeIds.Contains(edge.To)).ToList();

        var testCases = MergeList(baseGraph.TestCases, local.TestCases, remote.TestCases, testCase => testCase.Id, ref conflicts);

        var merged = new ProcessGraph { Nodes = nodes, Edges = edges, Variables = variables, TestCases = testCases };
        return new MergeResult(merged, conflicts);
    }

    private static List<TItem> MergeList<TItem>(
        List<TItem> baseItems,
        List<TItem> localItems,
        List<TItem> remoteItems,
        Func<TItem, string> keyOf,
        ref int conflicts)
    {
        var baseByKey = baseItems.ToDictionary(keyOf, StringComparer.Ordinal);
        var localByKey = localItems.ToDictionary(keyOf, StringComparer.Ordinal);
        var remoteByKey = remoteItems.ToDictionary(keyOf, StringComparer.Ordinal);

        // Local order first, then steps that only the other person has.
        var orderedKeys = localItems.Select(keyOf)
            .Concat(remoteItems.Select(keyOf).Where(key => !localByKey.ContainsKey(key)))
            .ToList();

        var result = new List<TItem>();
        foreach (var key in orderedKeys)
        {
            baseByKey.TryGetValue(key, out var baseItem);
            localByKey.TryGetValue(key, out var localItem);
            remoteByKey.TryGetValue(key, out var remoteItem);

            var baseText = Describe(baseItem);
            var localText = Describe(localItem);
            var remoteText = Describe(remoteItem);

            TItem? chosen;
            if (localText == remoteText)
            {
                chosen = localItem;
            }
            else if (localText == baseText)
            {
                chosen = remoteItem;
            }
            else if (remoteText == baseText)
            {
                chosen = localItem;
            }
            else
            {
                conflicts++;
                chosen = localItem;
            }
            if (chosen is not null)
            {
                result.Add(chosen);
            }
        }
        return result;
    }

    private static string Describe<TItem>(TItem? item)
    {
        return item is null ? string.Empty : JsonSerializer.Serialize(item);
    }
}
