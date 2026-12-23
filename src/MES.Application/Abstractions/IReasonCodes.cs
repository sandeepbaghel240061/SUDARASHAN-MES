using MES.Domain.ReasonCodes;

namespace MES.Application.Abstractions;

/// <summary>What a module knows when it asks for a reason.</summary>
/// <param name="Context">Where the reason is asked for.</param>
/// <param name="ReasonCode">The code chosen from the shared catalog (null when the person typed free text only).</param>
/// <param name="FreeText">The comment or the old free-text reason.</param>
/// <param name="Facts">Quantity, minutes and the order, lot, machine or plant the event belongs to.</param>
public sealed record ReasonCapture(
    ReasonContext Context,
    string? ReasonCode,
    string? FreeText,
    ReasonEventFacts Facts);

/// <summary>The outcome of recording a reason: the text to store in the module's own reason field and the catalog link.</summary>
/// <param name="ReasonCodeId">The catalog entry, or null when only free text was given.</param>
/// <param name="Text">The reason text for the module's own field: the typed text, or the name of the code when no text was typed.</param>
/// <param name="NonconformanceId">The nonconformance raised by the quality rule of the code, if any.</param>
public sealed record ReasonResolution(Guid? ReasonCodeId, string? Text, Guid? NonconformanceId);

/// <summary>
/// The single entry point every module uses where a reason is captured. It checks the code against the catalog
/// (it exists, is active and is allowed in the context, a comment is given when the code asks for one), records
/// the event for cross-module analysis and runs the quality rule of the code. It adds rows to the current unit of
/// work and does not save: the calling module saves, so the event and the reason are stored together. Without the
/// reason code module nothing is checked and the free text is passed through.
/// </summary>
public interface IReasonCodeRecorder
{
    Task<ReasonResolution> RecordAsync(ReasonCapture capture, CancellationToken cancellationToken = default);
}

/// <summary>What the quality module needs to raise a nonconformance from a reason.</summary>
public sealed record ReasonQualityTrigger(
    ReasonCode ReasonCode,
    ReasonContext Context,
    string? Comment,
    ReasonEventFacts Facts);

/// <summary>
/// Implemented by the quality module: raises a nonconformance (and blocks the lot when the rule says so) when a
/// reason code with a quality rule is recorded in another module. Returns the new nonconformance, or null when
/// nothing was raised. Does not save and does not check permissions: the person already acted in the other module.
/// </summary>
public interface IReasonQualityActions
{
    Task<Guid?> RaiseFromReasonAsync(ReasonQualityTrigger trigger, CancellationToken cancellationToken = default);
}

/// <summary>Used when the reason code module is not installed.</summary>
internal sealed class NoReasonCodeRecorder : IReasonCodeRecorder
{
    public Task<ReasonResolution> RecordAsync(ReasonCapture capture, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new ReasonResolution(null, capture.FreeText, null));
    }
}

/// <summary>Used when the quality module is not installed: reasons never raise nonconformances.</summary>
internal sealed class NoReasonQualityActions : IReasonQualityActions
{
    public Task<Guid?> RaiseFromReasonAsync(ReasonQualityTrigger trigger, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Guid?>(null);
    }
}

/// <summary>A recorded reason as it is kept in the historical database (enum values as text).</summary>
public sealed record ArchivedReasonUsage(
    Guid Id,
    Guid TenantId,
    Guid ReasonCodeId,
    string Code,
    string Name,
    string Category,
    string? ParentCode,
    string Context,
    DateTimeOffset OccurredAtUtc,
    string RecordedBy,
    string? Comment,
    decimal? Quantity,
    decimal? Minutes,
    Guid? PlantId,
    Guid? MaterialId,
    Guid? MaterialLotId,
    Guid? ProductionOrderId,
    Guid? OrderOperationId,
    Guid? MachineId,
    Guid? MaintenanceWorkOrderId,
    Guid? NonconformanceId,
    string? SourceType,
    Guid? SourceId);

/// <summary>Filter for a query of recorded reasons in the historical database.</summary>
public sealed record ReasonUsageHistoryQuery(
    Guid TenantId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    ReasonCategory? Category,
    ReasonContext? Context,
    Guid? PlantId,
    Guid? MachineId,
    Guid? MaterialId,
    int MaximumRows);

/// <summary>
/// Recorded reasons in the historical database (ODS, connection string "MesArchive"). The live production database
/// (PDS) keeps recent rows; older ones move here for Pareto history. Without a historical database the live database
/// keeps every row.
/// </summary>
public interface IReasonCodeHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the rows; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedReasonUsage> usages, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedReasonUsage>> UsagesAsync(ReasonUsageHistoryQuery query, CancellationToken cancellationToken = default);
}
