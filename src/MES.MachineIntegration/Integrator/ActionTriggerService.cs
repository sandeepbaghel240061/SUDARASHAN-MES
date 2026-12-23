using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Application.Abstractions;
using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

/// <summary>Stores the point values of a run as JSON, so a retry of an action works on the data of the trigger.</summary>
internal static class ExecutionSnapshot
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ToJson(IEnumerable<PointReading> readings)
    {
        return JsonSerializer.Serialize(readings, JsonOptions);
    }

    public static PointReadingSet FromJson(string json)
    {
        var readings = JsonSerializer.Deserialize<List<PointReading>>(json, JsonOptions) ?? [];
        return new PointReadingSet(readings);
    }
}

/// <summary>The outcome of trying to trigger an action group.</summary>
internal enum TriggerOutcome
{
    /// <summary>The group is switched off or has no enabled actions.</summary>
    NotRunnable,
    /// <summary>The condition was false, so nothing was queued.</summary>
    ConditionFalse,
    /// <summary>The condition could not be calculated (for example a point has no value yet).</summary>
    ConditionFailed,
    Queued,
}

/// <summary>
/// Decides whether an action group runs for a trigger and, when it does, puts one run per enabled action in the
/// queue. Nothing is executed here: the actions are carried out by the action processor, so a slow action never
/// delays the processing of machine values. The caller saves the changes.
/// </summary>
internal sealed class ActionTriggerService(IApplicationDbContext dbContext)
{
    /// <param name="group">The action group with its points and actions loaded.</param>
    /// <param name="trigger">What triggered the group.</param>
    /// <param name="triggerTagId">The point whose change triggered the group (point-change trigger only).</param>
    /// <param name="index">The points of the gateway.</param>
    /// <param name="snapshotByTagId">The current values of the points.</param>
    /// <param name="previousValueByTagId">Values before the change, for the <c>.Previous</c> property.</param>
    /// <param name="state">Run-time bookkeeping of the group (created by the caller when missing).</param>
    public TriggerOutcome Trigger(
        ActionGroup group,
        ActionTrigger trigger,
        Guid? triggerTagId,
        PointIndex index,
        IReadOnlyDictionary<Guid, TagSnapshot> snapshotByTagId,
        IReadOnlyDictionary<Guid, string?> previousValueByTagId,
        ActionGroupState state,
        DateTimeOffset nowUtc)
    {
        var enabledActions = group.Actions
            .Where(action => action.IsEnabled)
            .OrderBy(action => action.Sequence)
            .ThenBy(action => action.Code)
            .ToList();
        if (!group.IsEnabled || enabledActions.Count == 0)
        {
            return TriggerOutcome.NotRunnable;
        }

        var readings = ReadPoints(group, index, snapshotByTagId, previousValueByTagId);
        var condition = ConditionFor(group, trigger);
        if (condition is not null)
        {
            try
            {
                var formula = Formula.Parse(condition);
                if (!formula.EvaluateCondition(readings))
                {
                    state.ConditionWasFalse();
                    return TriggerOutcome.ConditionFalse;
                }
            }
            catch (FormulaException exception)
            {
                state.ConditionFailed(exception.Message);
                return TriggerOutcome.ConditionFailed;
            }
        }

        var snapshotJson = ExecutionSnapshot.ToJson(readings.All);
        foreach (var action in enabledActions)
        {
            dbContext.ActionExecutions.Add(new ActionExecution(
                group.EdgeGatewayId,
                group.Id,
                action.Id,
                action.Code,
                group.Code,
                action.Sequence,
                trigger,
                triggerTagId,
                action.SynchronizationQueue,
                action.IsPersistent,
                action.MaximumAttempts,
                snapshotJson,
                nowUtc));
        }
        state.Triggered(nowUtc, trigger);
        return TriggerOutcome.Queued;
    }

    private static string? ConditionFor(ActionGroup group, ActionTrigger trigger)
    {
        return trigger switch
        {
            ActionTrigger.Interval => group.IntervalCondition,
            ActionTrigger.PointChange => group.ChangeCondition,
            _ => null,
        };
    }

    /// <summary>The readings of all points of the group.</summary>
    public static PointReadingSet ReadPoints(
        ActionGroup group,
        PointIndex index,
        IReadOnlyDictionary<Guid, TagSnapshot> snapshotByTagId,
        IReadOnlyDictionary<Guid, string?> previousValueByTagId)
    {
        var readings = new PointReadingSet();
        foreach (var groupPoint in group.Points)
        {
            var point = index.ByTagId(groupPoint.TagId);
            if (point is null)
            {
                continue;
            }
            var snapshot = snapshotByTagId.GetValueOrDefault(point.Tag.Id);
            var previousValue = snapshot?.Value;
            if (previousValueByTagId.TryGetValue(point.Tag.Id, out var valueBeforeChange))
            {
                previousValue = valueBeforeChange;
            }
            var quality = TagQuality.Uncertain;
            if (snapshot?.Quality is { } snapshotQuality)
            {
                quality = snapshotQuality;
            }
            readings.Add(new PointReading(
                point.Alias,
                point.Tag.DataType,
                snapshot?.Value,
                quality,
                snapshot?.SourceTimestampUtc,
                previousValue));
        }
        return readings;
    }
}
