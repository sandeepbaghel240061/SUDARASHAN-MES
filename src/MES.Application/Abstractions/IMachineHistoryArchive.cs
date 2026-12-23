namespace MES.Application.Abstractions;

public sealed record ArchivedTagSample(
    Guid Id,
    Guid TenantId,
    Guid TagId,
    Guid MachineId,
    string Value,
    decimal? NumericValue,
    string Quality,
    DateTimeOffset TimestampUtc);

public sealed record ArchivedStatePeriod(
    Guid Id,
    Guid TenantId,
    Guid MachineId,
    string State,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc);

public sealed record ArchivedMachineEvent(
    Guid Id,
    Guid TenantId,
    Guid MachineId,
    Guid? ConnectionId,
    string Kind,
    string Message,
    DateTimeOffset OccurredAtUtc);

public sealed record ArchivedMachineAlarm(
    Guid Id,
    Guid TenantId,
    Guid MachineId,
    Guid AlarmRuleId,
    string Code,
    string Message,
    string Severity,
    string TriggerValue,
    DateTimeOffset RaisedAtUtc,
    DateTimeOffset ClearedAtUtc,
    DateTimeOffset? AcknowledgedAtUtc,
    string? AcknowledgedBy,
    Guid? AndonCallId);

/// <summary>
/// The historical database (ODS, connection string "MesArchive"). The live production database (PDS) keeps only
/// recent machine history; older history is moved here. When no archive is configured, old history is deleted after
/// its retention period instead.
/// </summary>
public interface IMachineHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the rows to the archive. Rows already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(
        IReadOnlyList<ArchivedTagSample> tagSamples,
        IReadOnlyList<ArchivedStatePeriod> statePeriods,
        IReadOnlyList<ArchivedMachineEvent> machineEvents,
        IReadOnlyList<ArchivedMachineAlarm> machineAlarms,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedTagSample>> TagHistoryAsync(
        Guid tenantId,
        Guid tagId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int maximumPoints,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Machine state periods that started inside the time range, newest first (used by reports).
    /// Returns at most <paramref name="maximumRows"/> periods.
    /// </summary>
    Task<IReadOnlyList<ArchivedStatePeriod>> StatePeriodsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Machine alarms that were raised inside the time range, newest first (used by reports).
    /// Returns at most <paramref name="maximumRows"/> alarms.
    /// </summary>
    Task<IReadOnlyList<ArchivedMachineAlarm>> AlarmsAsync(
        Guid tenantId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        int maximumRows,
        CancellationToken cancellationToken = default);
}
