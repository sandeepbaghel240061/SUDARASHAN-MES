using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Integrator;
using Microsoft.Extensions.Logging;

namespace MES.EdgeGateway.Integrator;

/// <summary>Where the engine sends a write to a machine (the connection runners of the gateway).</summary>
public interface IEdgeWriteDispatcher
{
    /// <summary>Queues the write on the connection. Returns false when the connection is not running here.</summary>
    bool TryQueueWrite(EdgeWriteCommand command);
}

/// <summary>Settings of the Machine Integrator client part of the gateway.</summary>
public sealed class EdgeIntegratorSettings
{
    /// <summary>The folder where Log to file actions write. A relative path starts in the gateway data folder.</summary>
    public string LogDirectory { get; set; } = "integrator-logs";

    /// <summary>A point change older than this (a value replayed after an outage) does not trigger action groups.</summary>
    public int MaximumTriggerAgeSeconds { get; set; } = 60;

    /// <summary>A queued action that is not persistent is dropped when it waited longer than this.</summary>
    public int NonPersistentExpirySeconds { get; set; } = 300;

    /// <summary>Most action runs carried out in one round.</summary>
    public int MaximumRunsPerRound { get; set; } = 50;

    /// <summary>Finished runs that the MES confirmed are deleted from the local database after this many days.</summary>
    public int KeepReportedRunsDays { get; set; } = 7;

    /// <summary>Most finished runs reported to the MES with one upload.</summary>
    public int MaximumReportsPerUpload { get; set; } = 200;
}

/// <summary>
/// The action engine of the Machine Integrator client. It watches the values the gateway reads, decides which action
/// groups are triggered (start-up, shut-down, refresh, interval, point change, each with an optional formula), puts
/// their actions in the local queue and carries them out: log to file and write to a point here next to the machines,
/// start a process and raise an Andon call through the MES. Everything is kept in the local database, so queued
/// actions are not lost when the MES is unreachable or the client restarts, and every finished run is reported.
/// </summary>
public sealed class EdgeIntegratorEngine
{
    private readonly IntegratorStore _store;
    private readonly IEdgeWriteDispatcher _writeDispatcher;
    private readonly EdgeIntegratorSettings _settings;
    private readonly string _logDirectory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _logFileLock = new(1, 1);

    private readonly Dictionary<Guid, PointValue> _valueByTagId = [];
    private readonly Dictionary<Guid, DateTimeOffset> _lastIntervalByGroup = [];
    private readonly Dictionary<Guid, long> _conditionFalseCountByGroup = [];

    private IReadOnlyList<EdgeActionGroupDefinition> _groups = [];
    private Dictionary<Guid, List<EdgeActionGroupDefinition>> _groupsByTriggerTag = [];
    private Dictionary<string, WritablePoint> _pointByAlias = new(StringComparer.OrdinalIgnoreCase);
    private bool _isActive;
    private bool _hasStarted;
    private int _appliedConfigurationVersion = -1;

    private sealed record PointValue(string Value, TagQuality Quality, DateTimeOffset TimestampUtc, string? PreviousValue);

    private sealed record WritablePoint(Guid ConnectionId, EdgeTagDefinition Tag);

    public EdgeIntegratorEngine(
        IntegratorStore store,
        IEdgeWriteDispatcher writeDispatcher,
        EdgeIntegratorSettings settings,
        string dataDirectory,
        TimeProvider timeProvider,
        ILogger logger)
    {
        _store = store;
        _writeDispatcher = writeDispatcher;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
        _logDirectory = Path.GetFullPath(Path.Combine(dataDirectory, settings.LogDirectory));
    }

    /// <summary>True when the gateway runs its action groups itself (mode Edge) and has at least one.</summary>
    public bool IsActive
    {
        get
        {
            lock (_lock)
            {
                return _isActive;
            }
        }
    }

    // ---- configuration --------------------------------------------------------------------------

    /// <summary>
    /// Takes over the action groups of a new configuration. The first configuration after the client started runs the
    /// start-up groups; a later one (a refresh from the MES) runs the refresh groups.
    /// </summary>
    public void ApplyConfiguration(EdgeConfigurationDocument configuration)
    {
        lock (_lock)
        {
            var isEdgeMode = configuration.IntegratorMode == IntegratorExecutionMode.Edge;
            _groups = isEdgeMode ? configuration.ActionGroups ?? [] : [];
            _isActive = isEdgeMode;
            _groupsByTriggerTag = [];
            foreach (var group in _groups)
            {
                foreach (var point in group.Points.Where(groupPoint => groupPoint.IsTrigger))
                {
                    if (!_groupsByTriggerTag.TryGetValue(point.TagId, out var groupsOfTag))
                    {
                        groupsOfTag = [];
                        _groupsByTriggerTag[point.TagId] = groupsOfTag;
                    }
                    groupsOfTag.Add(group);
                }
            }

            _pointByAlias = new Dictionary<string, WritablePoint>(StringComparer.OrdinalIgnoreCase);
            foreach (var connection in configuration.Connections)
            {
                foreach (var tag in connection.Tags)
                {
                    var alias = PointAlias.For(connection.Code, tag.PointGroup, tag.Code);
                    _pointByAlias[alias] = new WritablePoint(connection.ConnectionId, tag);
                }
            }

            var nowUtc = _timeProvider.GetUtcNow();
            var knownGroupIds = _groups.Select(group => group.GroupId).ToHashSet();
            foreach (var groupId in _lastIntervalByGroup.Keys.Where(groupId => !knownGroupIds.Contains(groupId)).ToList())
            {
                _lastIntervalByGroup.Remove(groupId);
            }
            foreach (var group in _groups.Where(group => group.IntervalSeconds is not null))
            {
                _lastIntervalByGroup.TryAdd(group.GroupId, nowUtc);
            }

            var isFirstConfiguration = !_hasStarted;
            _hasStarted = true;
            if (!isEdgeMode || configuration.ConfigurationVersion == _appliedConfigurationVersion)
            {
                _appliedConfigurationVersion = configuration.ConfigurationVersion;
                return;
            }
            _appliedConfigurationVersion = configuration.ConfigurationVersion;
            if (isFirstConfiguration)
            {
                _store.RequeueInterruptedRuns(nowUtc);
                TriggerGroups(ActionTrigger.Startup, group => group.ExecuteOnStartup, nowUtc);
            }
            else
            {
                TriggerGroups(ActionTrigger.Refresh, group => group.ExecuteOnRefresh, nowUtc);
            }
        }
    }

    /// <summary>The gateway is disabled or has no configuration: no group is triggered until a configuration is applied.</summary>
    public void Deactivate()
    {
        lock (_lock)
        {
            _isActive = false;
            _groups = [];
            _groupsByTriggerTag = [];
        }
    }

    // ---- values ---------------------------------------------------------------------------------

    /// <summary>Takes the values the gateway just read. Point-change groups are triggered by changed trigger points.</summary>
    public void OnSamples(IReadOnlyList<EdgeSample> samples)
    {
        lock (_lock)
        {
            var nowUtc = _timeProvider.GetUtcNow();
            var changedTagIds = new List<Guid>();
            foreach (var sample in samples)
            {
                _valueByTagId.TryGetValue(sample.TagId, out var knownValue);
                var hasChanged = knownValue is null || knownValue.Value != sample.Value;
                var previousValue = hasChanged ? knownValue?.Value : knownValue!.PreviousValue;
                _valueByTagId[sample.TagId] = new PointValue(sample.Value, sample.Quality, sample.TimestampUtc, previousValue);
                var isFresh = nowUtc - sample.TimestampUtc <= TimeSpan.FromSeconds(_settings.MaximumTriggerAgeSeconds);
                if (hasChanged && isFresh && _isActive && _groupsByTriggerTag.ContainsKey(sample.TagId))
                {
                    changedTagIds.Add(sample.TagId);
                }
            }
            foreach (var tagId in changedTagIds.Distinct())
            {
                foreach (var group in _groupsByTriggerTag[tagId].Where(candidate => candidate.ExecuteOnPointChange))
                {
                    TriggerGroup(group, ActionTrigger.PointChange, tagId, nowUtc);
                }
            }
        }
    }

    // ---- triggers -------------------------------------------------------------------------------

    private void TriggerGroups(ActionTrigger trigger, Func<EdgeActionGroupDefinition, bool> select, DateTimeOffset nowUtc)
    {
        foreach (var group in _groups.Where(select))
        {
            TriggerGroup(group, trigger, null, nowUtc);
        }
    }

    private void TriggerGroup(EdgeActionGroupDefinition group, ActionTrigger trigger, Guid? triggerTagId, DateTimeOffset nowUtc)
    {
        if (group.Actions.Count == 0)
        {
            return;
        }
        var readings = ReadPoints(group, triggerTagId);
        var condition = trigger switch
        {
            ActionTrigger.Interval => group.IntervalCondition,
            ActionTrigger.PointChange => group.ChangeCondition,
            _ => null,
        };
        if (!string.IsNullOrWhiteSpace(condition))
        {
            try
            {
                if (!Formula.Parse(condition).EvaluateCondition(readings))
                {
                    _conditionFalseCountByGroup[group.GroupId] = _conditionFalseCountByGroup.GetValueOrDefault(group.GroupId) + 1;
                    return;
                }
            }
            catch (FormulaException exception)
            {
                _logger.LogWarning(
                    "The condition of action group {Group} could not be calculated: {Error}",
                    group.Code,
                    exception.Message);
                return;
            }
        }

        var snapshotJson = ExecutionSnapshot.ToJson(readings.All);
        var runs = new List<EdgeActionRun>();
        foreach (var action in group.Actions.OrderBy(definition => definition.Sequence).ThenBy(definition => definition.Code))
        {
            runs.Add(new EdgeActionRun
            {
                GroupId = group.GroupId,
                ActionId = action.ActionId,
                GroupCode = group.Code,
                ActionCode = action.Code,
                Sequence = action.Sequence,
                Type = action.Type,
                ParametersJson = action.ParametersJson,
                Trigger = trigger,
                TriggerTagId = triggerTagId,
                QueueName = action.SynchronizationQueue,
                IsPersistent = action.IsPersistent,
                MaximumAttempts = action.MaximumAttempts,
                RetryDelaySeconds = action.RetryDelaySeconds,
                SnapshotJson = snapshotJson,
                CreatedAtUtc = nowUtc,
                NextAttemptAtUtc = nowUtc,
            });
        }
        _store.Add(runs);
    }

    private PointReadingSet ReadPoints(EdgeActionGroupDefinition group, Guid? triggerTagId)
    {
        var readings = new PointReadingSet();
        foreach (var point in group.Points)
        {
            _valueByTagId.TryGetValue(point.TagId, out var value);
            var previousValue = value?.Value;
            if (point.TagId == triggerTagId)
            {
                previousValue = value?.PreviousValue;
            }
            readings.Add(new PointReading(
                point.Alias,
                point.DataType,
                value?.Value,
                value?.Quality ?? TagQuality.Uncertain,
                value?.TimestampUtc,
                previousValue));
        }
        return readings;
    }

    // ---- the round: time triggers, queue, housekeeping ---------------------------------------------

    /// <summary>One round of work: interval triggers, expiry, the local actions that are due, and housekeeping.</summary>
    public async Task<int> RunRoundAsync(CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        lock (_lock)
        {
            if (_isActive)
            {
                foreach (var group in _groups.Where(candidate => candidate.IntervalSeconds is not null))
                {
                    var lastCheck = _lastIntervalByGroup.GetValueOrDefault(group.GroupId, nowUtc);
                    if (nowUtc - lastCheck >= TimeSpan.FromSeconds(group.IntervalSeconds!.Value))
                    {
                        _lastIntervalByGroup[group.GroupId] = nowUtc;
                        TriggerGroup(group, ActionTrigger.Interval, null, nowUtc);
                    }
                }
            }
        }

        _store.AbandonStaleRuns(
            nowUtc.AddSeconds(-_settings.NonPersistentExpirySeconds),
            nowUtc,
            $"Not carried out within {_settings.NonPersistentExpirySeconds} s and the action is not persistent.");
        var carriedOut = await ExecuteDueLocalRunsAsync(nowUtc, cancellationToken);
        _store.PurgeReportedRuns(nowUtc.AddDays(-Math.Max(1, _settings.KeepReportedRunsDays)));
        return carriedOut;
    }

    /// <summary>Starts the shut-down groups and carries out what can be done locally. Called when the client stops.</summary>
    public async Task RunShutdownAsync(CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        lock (_lock)
        {
            if (!_isActive)
            {
                return;
            }
            TriggerGroups(ActionTrigger.Shutdown, group => group.ExecuteOnShutdown, nowUtc);
        }
        await ExecuteDueLocalRunsAsync(nowUtc, cancellationToken);
    }

    private async Task<int> ExecuteDueLocalRunsAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var maximumRuns = Math.Max(1, _settings.MaximumRunsPerRound);
        var dueRuns = _store.LoadDue(nowUtc, maximumRuns * 4);
        if (dueRuns.Count == 0)
        {
            return 0;
        }
        var queueHeads = _store.OldestUnfinishedRunByQueue();
        var started = 0;
        foreach (var run in dueRuns)
        {
            if (started >= maximumRuns)
            {
                break;
            }
            if (run.NeedsServer || !IsQueueHead(run, queueHeads))
            {
                continue;
            }
            started = started + 1;
            run.Start(_timeProvider.GetUtcNow());
            _store.Update(run);
            try
            {
                var result = await RunLocalActionAsync(run, cancellationToken);
                run.Succeed(_timeProvider.GetUtcNow(), result);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                run.ReturnToQueue(_timeProvider.GetUtcNow());
                _store.Update(run);
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Action {Action} of group {Group} failed (attempt {Attempt} of {Maximum}): {Error}",
                    run.ActionCode,
                    run.GroupCode,
                    run.Attempts,
                    run.MaximumAttempts,
                    exception.Message);
                run.Fail(_timeProvider.GetUtcNow(), exception.Message);
            }
            _store.Update(run);
        }
        return started;
    }

    private static bool IsQueueHead(EdgeActionRun run, IReadOnlyDictionary<string, Guid> queueHeads)
    {
        if (run.QueueName is null)
        {
            return true;
        }
        return queueHeads.TryGetValue(run.QueueName, out var headRunId) && headRunId == run.RunId;
    }

    // ---- actions that run next to the machines ----------------------------------------------------

    private async Task<string?> RunLocalActionAsync(EdgeActionRun run, CancellationToken cancellationToken)
    {
        var readings = ExecutionSnapshot.FromJson(run.SnapshotJson);
        switch (run.Type)
        {
            case ActionType.LogToFile:
                return await LogToFileAsync(run, readings, cancellationToken);
            case ActionType.WriteTags:
                return WriteTags(run, readings);
            default:
                throw new InvalidOperationException($"Action type {run.Type} is carried out by the MES.");
        }
    }

    private async Task<string?> LogToFileAsync(EdgeActionRun run, PointReadingSet readings, CancellationToken cancellationToken)
    {
        var parameters = ActionParameters.Read<LogToFileParameters>(run.ParametersJson);
        ActionParameters.ValidateLogFileName(parameters.FileName);
        var line = FormulaTemplate.Parse(parameters.Format).Expand(readings);

        Directory.CreateDirectory(_logDirectory);
        var path = Path.GetFullPath(Path.Combine(_logDirectory, parameters.FileName));
        if (!path.StartsWith(_logDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The log file must be inside the log folder.");
        }
        await _logFileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(path, line + Environment.NewLine, cancellationToken);
        }
        finally
        {
            _logFileLock.Release();
        }
        return parameters.FileName;
    }

    private string? WriteTags(EdgeActionRun run, PointReadingSet readings)
    {
        var parameters = ActionParameters.Read<WriteTagsParameters>(run.ParametersJson);
        var writes = new List<EdgeWriteCommand>();
        var expiresAtUtc = _timeProvider.GetUtcNow().AddSeconds(60);

        // Work out and check every value first, then send them: all or nothing.
        foreach (var assignment in parameters.Assignments)
        {
            WritablePoint? point;
            lock (_lock)
            {
                _pointByAlias.TryGetValue(assignment.PointAlias.Trim(), out point);
            }
            if (point is null)
            {
                throw new InvalidOperationException($"Point {assignment.PointAlias} does not exist on this gateway.");
            }
            if (point.Tag.Access == TagAccess.Read)
            {
                throw new InvalidOperationException($"Point {assignment.PointAlias} is read-only.");
            }
            var value = ActionParameters.ParseFormula(assignment.ValueFormula, $"value of {assignment.PointAlias}")
                .EvaluateToText(readings);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"The formula for {assignment.PointAlias} gave no value.");
            }
            var isNumericType = point.Tag.DataType is not (TagDataType.String or TagDataType.Boolean);
            if (isNumericType && SignalProcessing.ParseNumber(value) is null)
            {
                throw new InvalidOperationException($"Point {assignment.PointAlias} needs a number, the formula gave '{value}'.");
            }
            writes.Add(new EdgeWriteCommand(Guid.CreateVersion7(), point.ConnectionId, point.Tag.TagId, value, expiresAtUtc));
        }
        foreach (var write in writes)
        {
            if (!_writeDispatcher.TryQueueWrite(write))
            {
                throw new InvalidOperationException("The connection of the point is not running on this gateway.");
            }
        }
        return $"{writes.Count} value(s) queued for writing";
    }

    // ---- actions the MES carries out for the client -------------------------------------------------

    /// <summary>
    /// Takes the due runs that need the MES (start a process, raise an Andon call) for the next upload. They are
    /// marked as running until the answer arrives.
    /// </summary>
    public IReadOnlyList<EdgeForwardedAction> TakeForwardedActions(int maximumCount)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var dueRuns = _store.LoadDue(nowUtc, Math.Max(1, maximumCount) * 4);
        var queueHeads = _store.OldestUnfinishedRunByQueue();
        var forwarded = new List<EdgeForwardedAction>();
        foreach (var run in dueRuns)
        {
            if (forwarded.Count >= maximumCount)
            {
                break;
            }
            if (!run.NeedsServer || !IsQueueHead(run, queueHeads))
            {
                continue;
            }
            run.Start(nowUtc);
            _store.Update(run);
            forwarded.Add(new EdgeForwardedAction(
                run.RunId,
                run.GroupId,
                run.ActionId,
                run.Sequence,
                run.Trigger,
                run.TriggerTagId,
                run.QueueName,
                run.IsPersistent,
                run.MaximumAttempts,
                run.SnapshotJson,
                run.CreatedAtUtc));
        }
        return forwarded;
    }

    /// <summary>The upload did not get through: the forwarded runs wait again without using an attempt.</summary>
    public void ReturnForwardedActions(IReadOnlyList<EdgeForwardedAction> forwardedActions)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        foreach (var forwardedAction in forwardedActions)
        {
            var run = _store.Find(forwardedAction.RunId);
            if (run is null || run.Status != ActionExecutionStatus.Running)
            {
                continue;
            }
            run.ReturnToQueue(nowUtc);
            _store.Update(run);
        }
    }

    public void ApplyForwardedResults(IReadOnlyList<EdgeForwardedActionResult> results)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        foreach (var result in results)
        {
            var run = _store.Find(result.RunId);
            if (run is null || run.IsFinished)
            {
                continue;
            }
            if (result.Succeeded)
            {
                run.Succeed(nowUtc, result.Result);
                // The MES stored the run when it carried the action out, so there is nothing more to report.
                run.IsReported = true;
            }
            else
            {
                run.Fail(nowUtc, result.Error ?? "The MES could not carry out the action.");
            }
            _store.Update(run);
        }
    }

    // ---- reports ----------------------------------------------------------------------------------

    /// <summary>Finished runs the MES has not received yet.</summary>
    public IReadOnlyList<EdgeActionRunReport> TakeFinishedRunReports()
    {
        var runs = _store.LoadUnreportedFinishedRuns(_settings.MaximumReportsPerUpload);
        var reports = new List<EdgeActionRunReport>();
        foreach (var run in runs)
        {
            reports.Add(new EdgeActionRunReport(
                run.RunId,
                run.GroupId,
                run.ActionId,
                run.GroupCode,
                run.ActionCode,
                run.Sequence,
                run.Trigger,
                run.TriggerTagId,
                run.QueueName,
                run.IsPersistent,
                run.MaximumAttempts,
                run.SnapshotJson,
                run.Status,
                run.Attempts,
                run.CreatedAtUtc,
                run.StartedAtUtc,
                run.CompletedAtUtc ?? run.CreatedAtUtc,
                run.Error,
                run.Result));
        }
        return reports;
    }

    public void ConfirmRunReports(IReadOnlyList<EdgeActionRunReport> reports)
    {
        _store.MarkReported(reports.Select(report => report.RunId));
    }

    /// <summary>Counts for the health of the client: waiting and failed runs in the local queue.</summary>
    public (int Waiting, int Failed) QueueDepth()
    {
        return (_store.CountWithStatus(ActionExecutionStatus.Pending), _store.CountWithStatus(ActionExecutionStatus.Failed));
    }
}
