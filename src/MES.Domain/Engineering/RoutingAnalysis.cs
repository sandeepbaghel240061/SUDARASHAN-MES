using MES.Domain.Common;

namespace MES.Domain.Engineering;

public sealed record ScheduledOperation(
    int OperationNumber,
    IReadOnlyList<int> Predecessors,
    decimal DurationSeconds,
    decimal StartSeconds,
    decimal FinishSeconds,
    bool IsCritical);

/// <summary>Lead-time calculation for one quantity: parallel branches overlap, the critical path sets the total.</summary>
public sealed record RoutingSchedule(
    decimal Quantity,
    IReadOnlyList<ScheduledOperation> Operations,
    decimal LeadTimeSeconds,
    decimal TotalWorkSeconds,
    decimal LaborSeconds,
    decimal? BottleneckCycleSecondsPerUnit,
    int? BottleneckOperation);

/// <summary>
/// Operation precedence network of a routing revision. Without explicit links the operations form a simple
/// sequence by number. With links, operations without a predecessor start in parallel, and an operation starts
/// when all its predecessors have finished.
/// </summary>
public static class RoutingNetwork
{
    public static IReadOnlyDictionary<int, List<int>> Predecessors(RoutingRevision revision)
    {
        var numbers = revision.Operations.Select(routingOperation => routingOperation.OperationNumber).Order().ToList();
        var result = numbers.ToDictionary(number => number, _ => new List<int>());
        if (revision.Links.Count == 0)
        {
            for (var index = 1; index < numbers.Count; index++)
            {
                result[numbers[index]].Add(numbers[index - 1]);
            }
            return result;
        }
        foreach (var operationLink in revision.Links)
        {
            if (result.TryGetValue(operationLink.SuccessorNumber, out var list)
                && result.ContainsKey(operationLink.PredecessorNumber))
            {
                list.Add(operationLink.PredecessorNumber);
            }
        }
        return result;
    }

    public static bool HasCycle(RoutingRevision revision) => TopologicalOrder(Predecessors(revision)) is null;

    /// <summary>Kahn's algorithm; null when the precedence graph has a cycle.</summary>
    public static List<int>? TopologicalOrder(IReadOnlyDictionary<int, List<int>> predecessors)
    {
        var remaining = predecessors.ToDictionary(entry => entry.Key, entry => entry.Value.Distinct().Count());
        var successors = predecessors.Keys.ToDictionary(position => position, _ => new List<int>());
        foreach (var (node, operationPredecessors) in predecessors)
        {
            foreach (var predecessorOperation in operationPredecessors.Distinct())
            {
                successors[predecessorOperation].Add(node);
            }
        }
        var ready = new SortedSet<int>(remaining.Where(entry => entry.Value == 0).Select(entry => entry.Key));
        var order = new List<int>();
        while (ready.Count > 0)
        {
            var operationNumber = ready.Min;
            ready.Remove(operationNumber);
            order.Add(operationNumber);
            foreach (var successorNumber in successors[operationNumber])
            {
                if (--remaining[successorNumber] == 0)
                {
                    ready.Add(successorNumber);
                }
            }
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
        var predecessors = Predecessors(revision);
        if (TopologicalOrder(predecessors) is null)
        {
            issues.Add(new(IssueSeverity.Error, null, "The operation links contain a loop."));
        }
        if (revision.Links.Count > 0)
        {
            var finals = predecessors.Keys
                .Where(position => predecessors.Values.All(predecessorList => !predecessorList.Contains(position)))
                .ToList();
            if (finals.Count > 1)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    null,
                    $"Operations {string.Join(", ", finals)} have no successor; normally all branches join in one final operation."));
            }
        }
        foreach (var operation in revision.Operations.OrderBy(routingOperation => routingOperation.OperationNumber))
        {
            if (operation.WorkCenterId is null && operation.ResourceId is null)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    operation.OperationNumber,
                    "No work center or resource is assigned."));
            }
            if (operation.TaktTimeSeconds is { } takt && operation.CycleTimePerUnitSeconds > takt)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    operation.OperationNumber,
                    $"Cycle time per unit ({operation.CycleTimePerUnitSeconds:0.##} s) exceeds the takt time ({takt:0.##} s)."));
            }
            if (operation.Type == MasterData.OperationType.Inspection && operation.Checkpoints.Count == 0)
            {
                issues.Add(new(
                    IssueSeverity.Warning,
                    operation.OperationNumber,
                    "An inspection operation has no quality checkpoints."));
            }
        }
        return issues;
    }

    /// <summary>Forward pass over the precedence network for a production quantity.</summary>
    public static RoutingSchedule Schedule(RoutingRevision revision, decimal quantity)
    {
        Guard.Positive(quantity, "Quantity");
        var predecessors = Predecessors(revision);
        var order = TopologicalOrder(predecessors) ?? throw new DomainException("The operation links contain a loop.");
        var operations = revision.Operations.ToDictionary(routingOperation => routingOperation.OperationNumber);
        var finish = new Dictionary<int, decimal>();
        var start = new Dictionary<int, decimal>();
        foreach (var operationNumber in order)
        {
            start[operationNumber] = predecessors[operationNumber].Count == 0
                ? 0
                : predecessors[operationNumber].Max(predecessorNumber => finish[predecessorNumber]);
            finish[operationNumber] = start[operationNumber] + operations[operationNumber].DurationSeconds(quantity);
        }
        var lead = finish.Count == 0 ? 0 : finish.Values.Max();

        // Backward pass marks the critical path (zero slack).
        var successors = order.ToDictionary(
            operationNumber => operationNumber,
            operationNumber => predecessors
                .Where(entry => entry.Value.Contains(operationNumber))
                .Select(entry => entry.Key)
                .ToList());
        var latestFinish = new Dictionary<int, decimal>();
        foreach (var operationNumber in Enumerable.Reverse(order))
        {
            latestFinish[operationNumber] = successors[operationNumber].Count == 0
                ? lead
                : successors[operationNumber].Min(
                    successorNumber =>
                        latestFinish[successorNumber] - operations[successorNumber].DurationSeconds(quantity));
        }

        var scheduled = order
            .Select(operationNumber => new ScheduledOperation(
                operationNumber,
                predecessors[operationNumber].Order().ToList(),
                Math.Round(operations[operationNumber].DurationSeconds(quantity), 3),
                Math.Round(start[operationNumber], 3),
                Math.Round(finish[operationNumber], 3),
                latestFinish[operationNumber] - finish[operationNumber] == 0))
            .ToList();
        var bottleneck = revision.Operations
            .OrderByDescending(routingOperation => routingOperation.CycleTimePerUnitSeconds)
            .FirstOrDefault();
        return new RoutingSchedule(quantity, scheduled, Math.Round(lead, 3),
            Math.Round(revision.Operations.Sum(routingOperation => routingOperation.DurationSeconds(quantity)), 3),
            Math.Round(
                revision.Operations.Sum(
                    routingOperation => routingOperation.DurationSeconds(quantity) * routingOperation.LaborCount),
                3),
            bottleneck is null ? null : Math.Round(bottleneck.CycleTimePerUnitSeconds, 3), bottleneck?.OperationNumber);
    }
}

/// <summary>What production needs a routing for.</summary>
public sealed record RoutingSelectionCriteria(
    Guid ProductId,
    DateTimeOffset At,
    Guid? PlantId = null,
    Guid? ProductionLineId = null,
    Guid? WorkCenterId = null,
    Guid? ProductVariantId = null,
    decimal? Quantity = null,
    RoutingType? Type = null);

/// <summary>
/// Conditional routing selection. A routing qualifies when it is active, has a revision effective at the date and
/// every scope condition it sets matches. Among qualifying routings the most specific scope wins
/// (work center over line over plant over global, variant-specific over generic), then Standard over Alternate, then
/// the lower alternative number. Rework routings are only returned when asked for explicitly.
/// </summary>
public static class RoutingSelector
{
    public static (Routing Routing, RoutingRevision Revision)? Select(
        IEnumerable<Routing> routings,
        RoutingSelectionCriteria routingSelectionCriteria)
    {
        return Rank(routings, routingSelectionCriteria)
            .Select(candidate => ((Routing, RoutingRevision)?)(candidate.Routing, candidate.Revision))
            .FirstOrDefault();
    }

    public static IEnumerable<(Routing Routing, RoutingRevision Revision, int Score)> Rank(
        IEnumerable<Routing> routings,
        RoutingSelectionCriteria routingSelectionCriteria)
    {
        var candidates = new List<(Routing, RoutingRevision, int)>();
        foreach (var routing in routings)
        {
            if (!routing.IsActive || routing.ProductId != routingSelectionCriteria.ProductId)
            {
                continue;
            }
            if (routingSelectionCriteria.Type is { } wanted
                ? routing.Type != wanted
                : routing.Type == RoutingType.Rework)
            {
                continue;
            }
            if (routing.PlantId is { } plant && plant != routingSelectionCriteria.PlantId)
            {
                continue;
            }
            if (routing.ProductionLineId is { } line && line != routingSelectionCriteria.ProductionLineId)
            {
                continue;
            }
            if (routing.WorkCenterId is { } workCenterId && workCenterId != routingSelectionCriteria.WorkCenterId)
            {
                continue;
            }
            if (routing.ProductVariantId is { } variant && variant != routingSelectionCriteria.ProductVariantId)
            {
                continue;
            }
            if (routingSelectionCriteria.Quantity is { } quantity
                && ((routing.MinLotSize is { } min && quantity < min)
                    || (routing.MaxLotSize is { } max && quantity > max)))
            {
                continue;
            }
            var revision = routing.EffectiveRevision(routingSelectionCriteria.At);
            if (revision is null)
            {
                continue;
            }
            var score = (routing.WorkCenterId is null
                ? 0
                : 8) + (routing.ProductionLineId is null
                    ? 0
                    : 4) + (routing.PlantId is null ? 0 : 2) + (routing.ProductVariantId is null ? 0 : 16);
            candidates.Add((routing, revision, score));
        }
        return candidates
            .OrderByDescending(candidate => candidate.Item3)
            .ThenBy(candidate => candidate.Item1.Type)
            .ThenBy(candidate => candidate.Item1.Alternative)
            .ThenBy(candidate => candidate.Item1.Code);
    }
}
