namespace MES.Application.Abstractions;

/// <summary>A finished Machine Integrator action run, as stored in the historical database.</summary>
public sealed record ArchivedActionExecution(
    Guid Id,
    Guid TenantId,
    Guid EdgeGatewayId,
    Guid ActionGroupId,
    string GroupCode,
    string ActionCode,
    string Trigger,
    string Status,
    int Attempts,
    string SnapshotJson,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? Error,
    string? Result);

/// <summary>
/// The historical database (ODS) side of the Machine Integrator. The live production database (PDS) keeps the open
/// and recent action runs; finished runs older than the live window move here, where they stay for audit and reports.
/// </summary>
public interface IActionExecutionArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the runs; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedActionExecution> executions, CancellationToken cancellationToken = default);
}
