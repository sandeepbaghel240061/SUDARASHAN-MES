using MES.Domain.Common;

namespace MES.Domain.Engineering;

public sealed record ScheduledOperation(int OperationNumber, IReadOnlyList<int> Predecessors, decimal DurationSeconds, decimal StartSeconds, decimal FinishSeconds, bool IsCritical);

/// <summary>Lead-time calculation for one quantity: parallel branches overlap, the critical path sets the total.</summary>
public sealed record RoutingSchedule(decimal Quantity, IReadOnlyList<ScheduledOperation> Operations, decimal LeadTimeSeconds, decimal TotalWorkSeconds,
    decimal LaborSeconds, decimal? BottleneckCycleSecondsPerUnit, int? BottleneckOperation);

/// <summary>
/// Operation precedence network of a routing revision. Without explicit links the operations form a simple
/// sequence by number. With links, operations without a predecessor start in parallel, and an operation starts
/// when all its predecessors have finished.
/// </summary>
public static class RoutingNetwork
{
    public static IReadOnlyDictionary<int, List<int>> Predecessors(RoutingRevision revision)
    {
        var numbers = revision.Operations.Select(o => o.OperationNumber).Order().ToList();
        var result = numbers.ToDictionary(n => n, _ => new List<int>());
        if (revision.Links.Count == 0)
        {
            for (var i = 1; i < numbers.Count; i++) result[numbers[i]].Add(numbers[i - 1]);
            return result;
        }
        foreach (var l in revision.Links)
            if (result.TryGetValue(l.SuccessorNumber, out var list) && result.ContainsKey(l.PredecessorNumber)) list.Add(l.PredecessorNumber);
        return result;
    }

    public static bool HasCycle(RoutingRevision revision) => TopologicalOrder(Predecessors(revision)) is null;

    /// <summary>Kahn's algorithm; null when the precedence graph has a cycle.</summary>
    public static List<int>? TopologicalOrder(IReadOnlyDictionary<int, List<int>> predecessors)
    {
        var remaining = predecessors.ToDictionary(kv => kv.Key, kv => kv.Value.Distinct().Count());
        var successors = predecessors.Keys.ToDictionary(k => k, _ => new List<int>());
        foreach (var (node, preds) in predecessors)
            foreach (var p in preds.Distinct()) successors[p].Add(node);
        var ready = new SortedSet<int>(remaining.Where(kv => kv.Value == 0).Select(kv => kv.Key));
        var order = new List<int>();
        while (ready.Count > 0)
        {
            var n = ready.Min;
            ready.Remove(n);
            order.Add(n);
            foreach (var s in successors[n])
                if (--remaining[s] == 0) ready.Add(s);
        }
        return order.Count == predecessors.Count ? order : null;
    }

    public static IReadOnlyList<ValidationIssue> Validate(RoutingRevision revision)
    {
        var issues = new List<ValidationIssue>();
        if (revision.Operations.Count == 0)
        {
            issues.Add(new(IssueSeverity.Error, null, "The revision has no operations."));
            return issues;
        }
        var preds = Predecessors(revision);
        if (TopologicalOrder(preds) is null) issues.Add(new(IssueSeverity.Error, null, "The operation links contain a loop."));
        if (revision.Links.Count > 0)
        {
            var finals = preds.Keys.Where(k => preds.Values.All(v => !v.Contains(k))).ToList();
            if (finals.Count > 1)
                issues.Add(new(IssueSeverity.Warning, null, $"Operations {string.Join(", ", finals)} have no successor; normally all branches join in one final operation."));
        }
        foreach (var op in revision.Operations.OrderBy(o => o.OperationNumber))
        {
            if (op.WorkCenterId is null && op.ResourceId is null)
                issues.Add(new(IssueSeverity.Warning, op.OperationNumber, "No work center or resource is assigned."));
            if (op.TaktTimeSeconds is { } takt && op.CycleTimePerUnitSeconds > takt)
                issues.Add(new(IssueSeverity.Warning, op.OperationNumber, $"Cycle time per unit ({op.CycleTimePerUnitSeconds:0.##} s) exceeds the takt time ({takt:0.##} s)."));
            if (op.Type == MasterData.OperationType.Inspection && op.Checkpoints.Count == 0)
                issues.Add(new(IssueSeverity.Warning, op.OperationNumber, "An inspection operation has no quality checkpoints."));
        }
        return issues;
    }

    /// <summary>Forward pass over the precedence network for a production quantity.</summary>
    public static RoutingSchedule Schedule(RoutingRevision revision, decimal quantity)
    {
        Guard.Positive(quantity, "Quantity");
        var preds = Predecessors(revision);
        var order = TopologicalOrder(preds) ?? throw new DomainException("The operation links contain a loop.");
        var ops = revision.Operations.ToDictionary(o => o.OperationNumber);
        var finish = new Dictionary<int, decimal>();
        var start = new Dictionary<int, decimal>();
        foreach (var n in order)
        {
            start[n] = preds[n].Count == 0 ? 0 : preds[n].Max(p => finish[p]);
            finish[n] = start[n] + ops[n].DurationSeconds(quantity);
        }
        var lead = finish.Count == 0 ? 0 : finish.Values.Max();

        // Backward pass marks the critical path (zero slack).
        var successors = order.ToDictionary(n => n, n => preds.Where(kv => kv.Value.Contains(n)).Select(kv => kv.Key).ToList());
        var latestFinish = new Dictionary<int, decimal>();
        foreach (var n in Enumerable.Reverse(order))
            latestFinish[n] = successors[n].Count == 0 ? lead : successors[n].Min(s => latestFinish[s] - ops[s].DurationSeconds(quantity));

        var scheduled = order.Select(n => new ScheduledOperation(n, preds[n].Order().ToList(), Math.Round(ops[n].DurationSeconds(quantity), 3),
            Math.Round(start[n], 3), Math.Round(finish[n], 3), latestFinish[n] - finish[n] == 0)).ToList();
        var bottleneck = revision.Operations.OrderByDescending(o => o.CycleTimePerUnitSeconds).FirstOrDefault();
        return new RoutingSchedule(quantity, scheduled, Math.Round(lead, 3),
            Math.Round(revision.Operations.Sum(o => o.DurationSeconds(quantity)), 3),
            Math.Round(revision.Operations.Sum(o => o.DurationSeconds(quantity) * o.LaborCount), 3),
            bottleneck is null ? null : Math.Round(bottleneck.CycleTimePerUnitSeconds, 3), bottleneck?.OperationNumber);
    }
}

/// <summary>What production needs a routing for.</summary>
public sealed record RoutingSelectionCriteria(Guid ProductId, DateTimeOffset At, Guid? PlantId = null, Guid? ProductionLineId = null, Guid? WorkCenterId = null,
    Guid? ProductVariantId = null, decimal? Quantity = null, RoutingType? Type = null);

/// <summary>
/// Conditional routing selection. A routing qualifies when it is active, has a revision effective at the date and
/// every scope condition it sets matches. Among qualifying routings the most specific scope wins
/// (work center over line over plant over global, variant-specific over generic), then Standard over Alternate, then
/// the lower alternative number. Rework routings are only returned when asked for explicitly.
/// </summary>
public static class RoutingSelector
{
    public static (Routing Routing, RoutingRevision Revision)? Select(IEnumerable<Routing> routings, RoutingSelectionCriteria c)
        => Rank(routings, c).Select(x => ((Routing, RoutingRevision)?)(x.Routing, x.Revision)).FirstOrDefault();

    public static IEnumerable<(Routing Routing, RoutingRevision Revision, int Score)> Rank(IEnumerable<Routing> routings, RoutingSelectionCriteria c)
    {
        var candidates = new List<(Routing, RoutingRevision, int)>();
        foreach (var r in routings)
        {
            if (!r.IsActive || r.ProductId != c.ProductId) continue;
            if (c.Type is { } wanted ? r.Type != wanted : r.Type == RoutingType.Rework) continue;
            if (r.PlantId is { } plant && plant != c.PlantId) continue;
            if (r.ProductionLineId is { } line && line != c.ProductionLineId) continue;
            if (r.WorkCenterId is { } wc && wc != c.WorkCenterId) continue;
            if (r.ProductVariantId is { } variant && variant != c.ProductVariantId) continue;
            if (c.Quantity is { } q && ((r.MinLotSize is { } min && q < min) || (r.MaxLotSize is { } max && q > max))) continue;
            var revision = r.EffectiveRevision(c.At);
            if (revision is null) continue;
            var score = (r.WorkCenterId is null ? 0 : 8) + (r.ProductionLineId is null ? 0 : 4) + (r.PlantId is null ? 0 : 2) + (r.ProductVariantId is null ? 0 : 16);
            candidates.Add((r, revision, score));
        }
        return candidates.OrderByDescending(x => x.Item3).ThenBy(x => x.Item1.Type).ThenBy(x => x.Item1.Alternative).ThenBy(x => x.Item1.Code);
    }
}
