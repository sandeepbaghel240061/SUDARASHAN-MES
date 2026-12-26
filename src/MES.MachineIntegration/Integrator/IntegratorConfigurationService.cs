using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Machines;
using MES.MachineIntegration.Services;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Integrator;

public interface IIntegratorConfigurationService
{
    /// <summary>The points of a gateway that can be added to its action groups.</summary>
    Task<IReadOnlyList<PointOptionDto>> PointsAsync(Guid gatewayId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ActionGroupSummaryDto>> ActionGroupsAsync(Guid? gatewayId, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> GetActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> CreateActionGroupAsync(ActionGroupRequest request, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> UpdateActionGroupAsync(Guid actionGroupId, ActionGroupRequest request, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> SetActionGroupEnabledAsync(Guid actionGroupId, bool enabled, CancellationToken cancellationToken = default);
    /// <summary>Copies an action group (points, triggers and actions) under a new code.</summary>
    Task<ActionGroupDto> DuplicateActionGroupAsync(Guid actionGroupId, string newCode, CancellationToken cancellationToken = default);
    Task DeleteActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default);

    Task<ActionGroupDto> AddActionAsync(Guid actionGroupId, ActionRequest request, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> UpdateActionAsync(Guid actionGroupId, Guid actionId, ActionRequest request, CancellationToken cancellationToken = default);
    Task<ActionGroupDto> RemoveActionAsync(Guid actionGroupId, Guid actionId, CancellationToken cancellationToken = default);

    /// <summary>Checks a formula and calculates it with the current point values (or the values given in the request).</summary>
    Task<TestFormulaResult> TestFormulaAsync(TestFormulaRequest request, CancellationToken cancellationToken = default);

    Task<ActionGroupExportDocument> ExportAsync(Guid gatewayId, CancellationToken cancellationToken = default);
    Task<ImportActionGroupsResult> ImportAsync(Guid gatewayId, ActionGroupExportDocument document, CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes the runtime configuration of a gateway: the gateway reloads its configuration at its next contact
    /// and the action groups that run on refresh are triggered. Returns the number of groups triggered.
    /// </summary>
    Task<int> RefreshGatewayAsync(Guid gatewayId, CancellationToken cancellationToken = default);

    /// <summary>Runs an action group once with the current point values (a test run). Returns the number of runs queued.</summary>
    Task<int> RunActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Configuration of the Machine Integrator: action groups with their points, triggers and actions. Formulas and
/// text macros are checked when they are saved, so a mistake is found in the editor and not on the shop floor.
/// </summary>
internal sealed class IntegratorConfigurationService(
    MachineData data,
    ActionTriggerService triggerService,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IIntegratorConfigurationService
{
    public const int ExportFormatVersion = 1;

    private IApplicationDbContext Db => data.Db;

    // ---- points ---------------------------------------------------------------------------------

    public async Task<IReadOnlyList<PointOptionDto>> PointsAsync(Guid gatewayId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var index = await LoadPointIndexAsync(gatewayId, cancellationToken);
        var options = new List<PointOptionDto>();
        foreach (var point in index.All.OrderBy(indexedPoint => indexedPoint.Alias))
        {
            options.Add(new PointOptionDto(
                point.Tag.Id,
                point.Alias,
                point.Connection.Code,
                point.Tag.Code,
                point.Tag.Name,
                point.Tag.DataType,
                point.Tag.Access,
                point.Tag.IsEnabled && point.Connection.IsEnabled));
        }
        return options;
    }

    // ---- action groups: read --------------------------------------------------------------------

    public async Task<IReadOnlyList<ActionGroupSummaryDto>> ActionGroupsAsync(
        Guid? gatewayId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var query = Db.ActionGroups.AsNoTracking().Include(actionGroup => actionGroup.Points).Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery().AsQueryable();
        if (gatewayId is not null)
        {
            query = query.Where(actionGroup => actionGroup.EdgeGatewayId == gatewayId);
        }
        var groups = await query.OrderBy(actionGroup => actionGroup.Code).ToListAsync(cancellationToken);
        var gatewayCodes = await GatewayCodesAsync(cancellationToken);
        var states = await Db.ActionGroupStates.AsNoTracking().ToDictionaryAsync(state => state.Id, cancellationToken);
        var counts = await ExecutionCountsAsync(cancellationToken);

        var summaries = new List<ActionGroupSummaryDto>();
        foreach (var group in groups)
        {
            summaries.Add(ToSummary(group, gatewayCodes, states.GetValueOrDefault(group.Id), counts));
        }
        return summaries;
    }

    public async Task<ActionGroupDto> GetActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: false, cancellationToken);
        return await ToDtoAsync(group, cancellationToken);
    }

    // ---- action groups: change ------------------------------------------------------------------

    public async Task<ActionGroupDto> CreateActionGroupAsync(
        ActionGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        await EnsureGatewayExistsAsync(request.EdgeGatewayId, cancellationToken);
        var group = new ActionGroup(request.EdgeGatewayId, ToSettings(request));
        var index = await LoadPointIndexAsync(request.EdgeGatewayId, cancellationToken);
        group.SetPoints(ToPointSettings(request.Points));
        ValidateGroup(group, index);
        Db.ActionGroups.Add(group);
        audit.Record(AuditAction.Created, nameof(ActionGroup), group.Id.ToString(), $"Action group {group.Code} created");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetActionGroupAsync(group.Id, cancellationToken);
    }

    public async Task<ActionGroupDto> UpdateActionGroupAsync(
        Guid actionGroupId,
        ActionGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: true, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(group, expectedVersion);
        }
        if (request.EdgeGatewayId != group.EdgeGatewayId)
        {
            throw new DomainException("An action group cannot move to another gateway. Duplicate or export and import it.");
        }
        var index = await LoadPointIndexAsync(group.EdgeGatewayId, cancellationToken);
        group.Update(ToSettings(request));
        group.SetPoints(ToPointSettings(request.Points));
        ValidateGroup(group, index);
        audit.Record(AuditAction.Updated, nameof(ActionGroup), group.Id.ToString(), $"Action group {group.Code} changed");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetActionGroupAsync(group.Id, cancellationToken);
    }

    public async Task<ActionGroupDto> SetActionGroupEnabledAsync(
        Guid actionGroupId,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: true, cancellationToken);
        var settings = new ActionGroupSettings(
            group.Code,
            group.Name,
            group.Comment,
            enabled,
            group.ExecuteOnStartup,
            group.ExecuteOnShutdown,
            group.ExecuteOnRefresh,
            group.IntervalSeconds,
            group.IntervalCondition,
            group.ExecuteOnPointChange,
            group.ChangeCondition);
        group.Update(settings);
        var verb = enabled ? "enabled" : "disabled";
        audit.Record(AuditAction.Updated, nameof(ActionGroup), group.Id.ToString(), $"Action group {group.Code} {verb}");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetActionGroupAsync(group.Id, cancellationToken);
    }

    public async Task<ActionGroupDto> DuplicateActionGroupAsync(
        Guid actionGroupId,
        string newCode,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var original = await LoadGroupAsync(actionGroupId, tracking: false, cancellationToken);
        var copy = new ActionGroup(
            original.EdgeGatewayId,
            new ActionGroupSettings(
                newCode,
                original.Name + " (copy)",
                original.Comment,
                IsEnabled: false,
                original.ExecuteOnStartup,
                original.ExecuteOnShutdown,
                original.ExecuteOnRefresh,
                original.IntervalSeconds,
                original.IntervalCondition,
                original.ExecuteOnPointChange,
                original.ChangeCondition));
        var pointSettings = original.Points
            .Select(point => new ActionGroupPointSettings(point.TagId, point.IsTrigger))
            .ToList();
        copy.SetPoints(pointSettings);
        foreach (var action in original.Actions.OrderBy(originalAction => originalAction.Sequence))
        {
            copy.AddAction(new ActionSettings(
                action.Code,
                action.Name,
                action.Comment,
                action.Sequence,
                action.Type,
                action.SynchronizationQueue,
                action.IsPersistent,
                action.MaximumAttempts,
                action.RetryDelaySeconds,
                action.IsEnabled,
                action.ParametersJson));
        }
        Db.ActionGroups.Add(copy);
        audit.Record(
            AuditAction.Created,
            nameof(ActionGroup),
            copy.Id.ToString(),
            $"Action group {copy.Code} created as a copy of {original.Code} (switched off until checked)");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetActionGroupAsync(copy.Id, cancellationToken);
    }

    public async Task DeleteActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: true, cancellationToken);
        // Runs that are still waiting would fail for a deleted group; they are dropped.
        var waitingRuns = await Db.ActionExecutions
            .Where(execution => execution.ActionGroupId == group.Id
                && (execution.Status == ActionExecutionStatus.Pending))
            .ToListAsync(cancellationToken);
        foreach (var run in waitingRuns)
        {
            run.Abandon(clock.UtcNow, $"Action group {group.Code} was deleted.");
        }
        Db.ActionGroups.Remove(group);
        audit.Record(AuditAction.Deleted, nameof(ActionGroup), group.Id.ToString(), $"Action group {group.Code} deleted");
        await Db.SaveChangesAsync(cancellationToken);
    }

    // ---- actions --------------------------------------------------------------------------------

    public async Task<ActionGroupDto> AddActionAsync(
        Guid actionGroupId,
        ActionRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ChangeActionsAsync(
            actionGroupId,
            (group, index) => group.AddAction(ToActionSettings(request)),
            $"Action {request.Code} added",
            cancellationToken);
    }

    public async Task<ActionGroupDto> UpdateActionAsync(
        Guid actionGroupId,
        Guid actionId,
        ActionRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ChangeActionsAsync(
            actionGroupId,
            (group, index) => group.UpdateAction(actionId, ToActionSettings(request)),
            $"Action {request.Code} changed",
            cancellationToken);
    }

    public async Task<ActionGroupDto> RemoveActionAsync(
        Guid actionGroupId,
        Guid actionId,
        CancellationToken cancellationToken = default)
    {
        return await ChangeActionsAsync(
            actionGroupId,
            (group, index) => group.RemoveAction(actionId),
            "Action removed",
            cancellationToken);
    }

    private async Task<ActionGroupDto> ChangeActionsAsync(
        Guid actionGroupId,
        Action<ActionGroup, PointIndex> change,
        string auditDescription,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: true, cancellationToken);
        var index = await LoadPointIndexAsync(group.EdgeGatewayId, cancellationToken);
        change(group, index);
        ValidateGroup(group, index);
        audit.Record(
            AuditAction.Updated,
            nameof(ActionGroup),
            group.Id.ToString(),
            $"{auditDescription} in action group {group.Code}");
        await Db.SaveChangesAsync(cancellationToken);
        return await GetActionGroupAsync(group.Id, cancellationToken);
    }

    // ---- formulas -------------------------------------------------------------------------------

    public async Task<TestFormulaResult> TestFormulaAsync(
        TestFormulaRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        Formula formula;
        try
        {
            formula = Formula.Parse(request.Formula);
        }
        catch (FormulaException exception)
        {
            return new TestFormulaResult(false, exception.Message, null, null, [], []);
        }

        var index = await LoadPointIndexAsync(request.EdgeGatewayId, cancellationToken);
        var snapshots = await LoadSnapshotsAsync(index, cancellationToken);
        var overrides = new Dictionary<string, string>(request.Overrides ?? [], StringComparer.OrdinalIgnoreCase);
        var readings = new PointReadingSet();
        var testedPoints = new List<TestedPointDto>();
        foreach (var alias in formula.PointAliases)
        {
            var point = index.ByAlias(alias);
            if (point is null)
            {
                testedPoints.Add(new TestedPointDto(alias, null, null, Found: false, WasOverridden: false));
                continue;
            }
            var snapshot = snapshots.GetValueOrDefault(point.Tag.Id);
            var value = snapshot?.Value;
            var quality = snapshot?.Quality ?? TagQuality.Uncertain;
            var wasOverridden = false;
            if (overrides.TryGetValue(alias, out var overrideValue))
            {
                value = overrideValue;
                quality = TagQuality.Good;
                wasOverridden = true;
            }
            readings.Add(new PointReading(point.Alias, point.Tag.DataType, value, quality, snapshot?.SourceTimestampUtc, snapshot?.Value));
            testedPoints.Add(new TestedPointDto(point.Alias, value, quality, Found: true, wasOverridden));
        }

        var missing = testedPoints.FirstOrDefault(testedPoint => !testedPoint.Found);
        if (missing is not null)
        {
            return new TestFormulaResult(
                false,
                $"Point {missing.Alias} does not exist on this gateway.",
                null,
                null,
                formula.PointAliases,
                testedPoints);
        }
        try
        {
            var result = formula.Evaluate(readings);
            return new TestFormulaResult(
                true,
                null,
                FormulaValue.ToText(result),
                DescribeType(result),
                formula.PointAliases,
                testedPoints);
        }
        catch (FormulaException exception)
        {
            // The formula is valid; it cannot be calculated with the current values.
            return new TestFormulaResult(true, exception.Message, null, null, formula.PointAliases, testedPoints);
        }
    }

    private static string DescribeType(object? result)
    {
        return result switch
        {
            null => "none",
            bool => "true/false",
            decimal => "number",
            _ => "text",
        };
    }

    // ---- export and import ----------------------------------------------------------------------

    public async Task<ActionGroupExportDocument> ExportAsync(Guid gatewayId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Read, cancellationToken);
        var gatewayCodes = await GatewayCodesAsync(cancellationToken);
        if (!gatewayCodes.TryGetValue(gatewayId, out var gatewayCode))
        {
            throw new NotFoundException("Edge gateway", gatewayId);
        }
        var index = await LoadPointIndexAsync(gatewayId, cancellationToken);
        var groups = await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .Where(actionGroup => actionGroup.EdgeGatewayId == gatewayId)
            .ToListAsync(cancellationToken);

        var exported = new List<ExportedActionGroup>();
        foreach (var group in groups.OrderBy(actionGroup => actionGroup.Code))
        {
            var points = new List<ExportedPoint>();
            foreach (var point in group.Points)
            {
                var indexed = index.ByTagId(point.TagId);
                if (indexed is not null)
                {
                    points.Add(new ExportedPoint(indexed.Alias, point.IsTrigger));
                }
            }
            var actions = group.Actions
                .OrderBy(action => action.Sequence)
                .Select(action => new ActionRequest(
                    action.Code,
                    action.Name,
                    action.Comment,
                    action.Sequence,
                    action.Type,
                    action.SynchronizationQueue,
                    action.IsPersistent,
                    action.MaximumAttempts,
                    action.RetryDelaySeconds,
                    action.IsEnabled,
                    action.ParametersJson))
                .ToList();
            exported.Add(new ExportedActionGroup(
                group.Code,
                group.Name,
                group.Comment,
                group.IsEnabled,
                group.ExecuteOnStartup,
                group.ExecuteOnShutdown,
                group.ExecuteOnRefresh,
                group.IntervalSeconds,
                group.IntervalCondition,
                group.ExecuteOnPointChange,
                group.ChangeCondition,
                points,
                actions));
        }
        return new ActionGroupExportDocument(ExportFormatVersion, gatewayCode, clock.UtcNow, exported);
    }

    public async Task<ImportActionGroupsResult> ImportAsync(
        Guid gatewayId,
        ActionGroupExportDocument document,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        await EnsureGatewayExistsAsync(gatewayId, cancellationToken);
        if (document.FormatVersion != ExportFormatVersion)
        {
            throw new DomainException($"Export format version {document.FormatVersion} is not supported.");
        }
        var index = await LoadPointIndexAsync(gatewayId, cancellationToken);
        var existingCodes = (await Db.ActionGroups
            .Select(actionGroup => actionGroup.Code)
            .ToListAsync(cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var messages = new List<string>();
        var imported = 0;
        var skipped = 0;
        foreach (var exported in document.ActionGroups)
        {
            try
            {
                if (existingCodes.Contains(exported.Code.Trim()))
                {
                    throw new DomainException("an action group with this code already exists");
                }
                var group = BuildImportedGroup(gatewayId, exported, index);
                ValidateGroup(group, index);
                Db.ActionGroups.Add(group);
                existingCodes.Add(group.Code);
                audit.Record(AuditAction.Created, nameof(ActionGroup), group.Id.ToString(), $"Action group {group.Code} imported");
                imported = imported + 1;
            }
            catch (DomainException exception)
            {
                skipped = skipped + 1;
                messages.Add($"{exported.Code}: skipped, {exception.Message}");
            }
        }
        if (imported > 0)
        {
            await Db.SaveChangesAsync(cancellationToken);
        }
        return new ImportActionGroupsResult(imported, skipped, messages);
    }

    private static ActionGroup BuildImportedGroup(Guid gatewayId, ExportedActionGroup exported, PointIndex index)
    {
        // Imported groups start switched off, so nothing runs before a person has checked them on this gateway.
        var group = new ActionGroup(
            gatewayId,
            new ActionGroupSettings(
                exported.Code,
                exported.Name,
                exported.Comment,
                IsEnabled: false,
                exported.ExecuteOnStartup,
                exported.ExecuteOnShutdown,
                exported.ExecuteOnRefresh,
                exported.IntervalSeconds,
                exported.IntervalCondition,
                exported.ExecuteOnPointChange,
                exported.ChangeCondition));
        var pointSettings = new List<ActionGroupPointSettings>();
        foreach (var exportedPoint in exported.Points)
        {
            var point = index.ByAlias(exportedPoint.Alias)
                ?? throw new DomainException($"point {exportedPoint.Alias} does not exist on this gateway");
            pointSettings.Add(new ActionGroupPointSettings(point.Tag.Id, exportedPoint.IsTrigger));
        }
        group.SetPoints(pointSettings);
        foreach (var exportedAction in exported.Actions)
        {
            group.AddAction(ToActionSettings(exportedAction));
        }
        return group;
    }

    // ---- refresh and test run -------------------------------------------------------------------

    public async Task<int> RefreshGatewayAsync(Guid gatewayId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Configure, cancellationToken);
        var gateway = await Db.EdgeGateways.FirstOrDefaultAsync(edgeGateway => edgeGateway.Id == gatewayId, cancellationToken)
            ?? throw new NotFoundException("Edge gateway", gatewayId);
        gateway.ConfigurationChanged();
        var queued = await TriggerGroupsAsync(
            gatewayId,
            ActionTrigger.Refresh,
            actionGroup => actionGroup.ExecuteOnRefresh,
            cancellationToken);
        audit.Record(
            AuditAction.Updated,
            nameof(EdgeGateway),
            gateway.Id.ToString(),
            $"Runtime configuration of gateway {gateway.Code} refreshed; {queued} action group(s) triggered");
        await Db.SaveChangesAsync(cancellationToken);
        return queued;
    }

    public async Task<int> RunActionGroupAsync(Guid actionGroupId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Machines.Operate, cancellationToken);
        var group = await LoadGroupAsync(actionGroupId, tracking: false, cancellationToken);
        if (!group.IsEnabled)
        {
            throw new DomainException($"Action group {group.Code} is switched off. Switch it on to run it.");
        }
        var runsOnEdge = await Db.EdgeGateways.AnyAsync(
            edgeGateway => edgeGateway.Id == group.EdgeGatewayId
                && edgeGateway.IntegratorMode == IntegratorExecutionMode.Edge,
            cancellationToken);
        if (runsOnEdge)
        {
            throw new ConflictException(
                "This gateway runs its action groups on the edge (Machine Integrator client). A manual run from the MES is not available for it.");
        }
        var queued = await TriggerGroupsAsync(
            group.EdgeGatewayId,
            ActionTrigger.Manual,
            actionGroup => actionGroup.Id == group.Id,
            cancellationToken);
        audit.Record(
            AuditAction.Updated,
            nameof(ActionGroup),
            group.Id.ToString(),
            $"{guard.ActorName} ran action group {group.Code} manually");
        await Db.SaveChangesAsync(cancellationToken);
        return queued;
    }

    private async Task<int> TriggerGroupsAsync(
        Guid gatewayId,
        ActionTrigger trigger,
        Func<ActionGroup, bool> selectGroup,
        CancellationToken cancellationToken)
    {
        var runsOnEdge = await Db.EdgeGateways.AnyAsync(
            edgeGateway => edgeGateway.Id == gatewayId && edgeGateway.IntegratorMode == IntegratorExecutionMode.Edge,
            cancellationToken);
        if (runsOnEdge)
        {
            // The gateway triggers its own groups (a refresh makes it reload its configuration and run them).
            return 0;
        }
        var groups = (await Db.ActionGroups
            .AsNoTracking()
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .Where(actionGroup => actionGroup.EdgeGatewayId == gatewayId && actionGroup.IsEnabled)
            .ToListAsync(cancellationToken)).Where(selectGroup).ToList();
        if (groups.Count == 0)
        {
            return 0;
        }
        var index = await LoadPointIndexAsync(gatewayId, cancellationToken);
        var snapshots = await LoadSnapshotsAsync(index, cancellationToken);
        var queued = 0;
        foreach (var group in groups)
        {
            var state = await Db.ActionGroupStates.FirstOrDefaultAsync(
                actionGroupState => actionGroupState.Id == group.Id,
                cancellationToken);
            if (state is null)
            {
                state = new ActionGroupState(group.Id);
                Db.ActionGroupStates.Add(state);
            }
            var outcome = triggerService.Trigger(
                group,
                trigger,
                null,
                index,
                snapshots,
                new Dictionary<Guid, string?>(),
                state,
                clock.UtcNow);
            if (outcome == TriggerOutcome.Queued)
            {
                queued = queued + 1;
            }
        }
        return queued;
    }

    // ---- validation -----------------------------------------------------------------------------

    /// <summary>
    /// Checks the whole group: its points belong to the gateway, its conditions and actions are valid, and every point
    /// they read is one of the group's points. Normalizes the parameters of the actions.
    /// </summary>
    private static void ValidateGroup(ActionGroup group, PointIndex index)
    {
        var groupAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var groupPoint in group.Points)
        {
            var point = index.ByTagId(groupPoint.TagId)
                ?? throw new DomainException("A point of the group does not belong to the gateway of the group.");
            groupAliases.Add(point.Alias);
        }
        CheckConditionAliases(group.IntervalCondition, "Interval condition", groupAliases);
        CheckConditionAliases(group.ChangeCondition, "Change condition", groupAliases);

        foreach (var action in group.Actions)
        {
            var (normalizedJson, readAliases) = ActionParameters.Validate(action.Type, action.ParametersJson);
            foreach (var alias in readAliases)
            {
                if (!groupAliases.Contains(alias))
                {
                    throw new DomainException(
                        $"Action {action.Code} uses point {alias}, which is not one of the points of action group {group.Code}. Add the point to the group first.");
                }
            }
            if (action.Type == ActionType.WriteTags)
            {
                CheckWriteTargets(action, index);
            }
            if (!string.Equals(normalizedJson, action.ParametersJson, StringComparison.Ordinal))
            {
                action.SetNormalizedParameters(normalizedJson);
            }
        }
    }

    private static void CheckConditionAliases(string? condition, string what, HashSet<string> groupAliases)
    {
        if (condition is null)
        {
            return;
        }
        var formula = ActionParameters.ParseFormula(condition, what);
        foreach (var alias in formula.PointAliases)
        {
            if (!groupAliases.Contains(alias))
            {
                throw new DomainException($"{what} uses point {alias}, which is not one of the points of the group.");
            }
        }
    }

    private static void CheckWriteTargets(ActionDefinition action, PointIndex index)
    {
        var parameters = ActionParameters.Read<WriteTagsParameters>(action.ParametersJson);
        foreach (var assignment in parameters.Assignments)
        {
            var target = index.ByAlias(assignment.PointAlias)
                ?? throw new DomainException($"Action {action.Code}: point {assignment.PointAlias} does not exist on this gateway.");
            if (!target.Tag.IsWritable)
            {
                throw new DomainException($"Action {action.Code}: point {target.Alias} is read-only, so nothing can be written to it.");
            }
        }
    }

    // ---- loading and mapping --------------------------------------------------------------------

    private async Task<ActionGroup> LoadGroupAsync(Guid actionGroupId, bool tracking, CancellationToken cancellationToken)
    {
        IQueryable<ActionGroup> query = Db.ActionGroups;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }
        var group = await query
            .Include(actionGroup => actionGroup.Points)
            .Include(actionGroup => actionGroup.Actions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(actionGroup => actionGroup.Id == actionGroupId, cancellationToken);
        if (group is null)
        {
            throw new NotFoundException("Action group", actionGroupId);
        }
        return group;
    }

    private async Task EnsureGatewayExistsAsync(Guid gatewayId, CancellationToken cancellationToken)
    {
        var exists = await Db.EdgeGateways.AnyAsync(edgeGateway => edgeGateway.Id == gatewayId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException("Edge gateway", gatewayId);
        }
    }

    private async Task<PointIndex> LoadPointIndexAsync(Guid gatewayId, CancellationToken cancellationToken)
    {
        var connections = await data
            .ConnectionsWithDetails(tracking: false)
            .Where(machineConnection => machineConnection.EdgeGatewayId == gatewayId)
            .ToListAsync(cancellationToken);
        return new PointIndex(connections);
    }

    private async Task<Dictionary<Guid, TagSnapshot>> LoadSnapshotsAsync(PointIndex index, CancellationToken cancellationToken)
    {
        var tagIds = index.All.Select(point => point.Tag.Id).ToList();
        return await Db.TagSnapshots
            .AsNoTracking()
            .Where(tagSnapshot => tagIds.Contains(tagSnapshot.Id))
            .ToDictionaryAsync(tagSnapshot => tagSnapshot.Id, cancellationToken);
    }

    private async Task<Dictionary<Guid, string>> GatewayCodesAsync(CancellationToken cancellationToken)
    {
        var gateways = await Db.EdgeGateways.AsNoTracking().ToListAsync(cancellationToken);
        return gateways.ToDictionary(edgeGateway => edgeGateway.Id, edgeGateway => edgeGateway.Code);
    }

    private async Task<Dictionary<Guid, (int Open, int Failed)>> ExecutionCountsAsync(CancellationToken cancellationToken)
    {
        var failedSince = clock.UtcNow.AddDays(-1);
        var rows = await Db.ActionExecutions
            .AsNoTracking()
            .Where(execution => execution.Status == ActionExecutionStatus.Pending
                || execution.Status == ActionExecutionStatus.Running
                || (execution.Status == ActionExecutionStatus.Failed && execution.CreatedAtUtc >= failedSince))
            .GroupBy(execution => new { execution.ActionGroupId, execution.Status })
            .Select(group => new { group.Key.ActionGroupId, group.Key.Status, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var counts = new Dictionary<Guid, (int Open, int Failed)>();
        foreach (var row in rows)
        {
            var current = counts.GetValueOrDefault(row.ActionGroupId);
            if (row.Status == ActionExecutionStatus.Failed)
            {
                current.Failed = current.Failed + row.Count;
            }
            else
            {
                current.Open = current.Open + row.Count;
            }
            counts[row.ActionGroupId] = current;
        }
        return counts;
    }

    private static ActionGroupSummaryDto ToSummary(
        ActionGroup group,
        Dictionary<Guid, string> gatewayCodes,
        ActionGroupState? state,
        Dictionary<Guid, (int Open, int Failed)> counts)
    {
        var count = counts.GetValueOrDefault(group.Id);
        return new ActionGroupSummaryDto(
            group.Id,
            group.Code,
            group.Name,
            group.EdgeGatewayId,
            gatewayCodes.GetValueOrDefault(group.EdgeGatewayId, "?"),
            group.IsEnabled,
            DescribeTriggers(group),
            group.Points.Count,
            group.Actions.Count,
            state?.LastTriggeredAtUtc,
            state?.TriggerCount ?? 0,
            count.Open,
            count.Failed);
    }

    private async Task<ActionGroupDto> ToDtoAsync(ActionGroup group, CancellationToken cancellationToken)
    {
        var gatewayCodes = await GatewayCodesAsync(cancellationToken);
        var state = await Db.ActionGroupStates.AsNoTracking()
            .FirstOrDefaultAsync(actionGroupState => actionGroupState.Id == group.Id, cancellationToken);
        var counts = await ExecutionCountsAsync(cancellationToken);
        var index = await LoadPointIndexAsync(group.EdgeGatewayId, cancellationToken);

        var points = new List<ActionGroupPointDto>();
        foreach (var groupPoint in group.Points)
        {
            var point = index.ByTagId(groupPoint.TagId);
            if (point is null)
            {
                continue;
            }
            points.Add(new ActionGroupPointDto(
                point.Tag.Id,
                point.Alias,
                point.Connection.Code,
                point.Tag.Code,
                point.Tag.DataType,
                groupPoint.IsTrigger));
        }
        var actions = group.Actions
            .OrderBy(action => action.Sequence)
            .ThenBy(action => action.Code)
            .Select(action => new ActionDto(
                action.Id,
                action.Code,
                action.Name,
                action.Comment,
                action.Sequence,
                action.Type,
                action.SynchronizationQueue,
                action.IsPersistent,
                action.MaximumAttempts,
                action.RetryDelaySeconds,
                action.IsEnabled,
                action.ParametersJson))
            .ToList();
        return new ActionGroupDto(
            ToSummary(group, gatewayCodes, state, counts),
            group.Comment,
            group.ExecuteOnStartup,
            group.ExecuteOnShutdown,
            group.ExecuteOnRefresh,
            group.IntervalSeconds,
            group.IntervalCondition,
            group.ExecuteOnPointChange,
            group.ChangeCondition,
            points.OrderBy(point => point.Alias).ToList(),
            actions,
            state?.LastTrigger,
            state?.ConditionFalseCount ?? 0,
            state?.LastConditionError,
            group.Version);
    }

    internal static string DescribeTriggers(ActionGroup group)
    {
        var parts = new List<string>();
        if (group.ExecuteOnStartup)
        {
            parts.Add("start-up");
        }
        if (group.ExecuteOnShutdown)
        {
            parts.Add("shut-down");
        }
        if (group.ExecuteOnRefresh)
        {
            parts.Add("refresh");
        }
        if (group.IntervalSeconds is { } intervalSeconds)
        {
            var text = $"every {intervalSeconds} s";
            if (group.IntervalCondition is not null)
            {
                text = text + " when condition";
            }
            parts.Add(text);
        }
        if (group.ExecuteOnPointChange)
        {
            var text = "point change";
            if (group.ChangeCondition is not null)
            {
                text = text + " when condition";
            }
            parts.Add(text);
        }
        if (parts.Count == 0)
        {
            return "manual only";
        }
        return string.Join(", ", parts);
    }

    private static ActionGroupSettings ToSettings(ActionGroupRequest request)
    {
        return new ActionGroupSettings(
            request.Code,
            request.Name,
            request.Comment,
            request.IsEnabled,
            request.ExecuteOnStartup,
            request.ExecuteOnShutdown,
            request.ExecuteOnRefresh,
            request.IntervalSeconds,
            request.IntervalCondition,
            request.ExecuteOnPointChange,
            request.ChangeCondition);
    }

    private static List<ActionGroupPointSettings> ToPointSettings(IReadOnlyList<ActionGroupPointRequest> points)
    {
        return points.Select(point => new ActionGroupPointSettings(point.TagId, point.IsTrigger)).ToList();
    }

    private static ActionSettings ToActionSettings(ActionRequest request)
    {
        return new ActionSettings(
            request.Code,
            request.Name,
            request.Comment,
            request.Sequence,
            request.Type,
            request.SynchronizationQueue,
            request.IsPersistent,
            request.MaximumAttempts,
            request.RetryDelaySeconds,
            request.IsEnabled,
            request.ParametersJson);
    }
}
