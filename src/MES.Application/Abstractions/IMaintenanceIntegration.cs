using MES.Domain.Production;

namespace MES.Application.Abstractions;

/// <summary>
/// The resources an operation is about to use: the machine and the operator, as chosen for a start or a production
/// report (or as allocated by dispatching when none is chosen). <paramref name="IsStart"/> is false for a production
/// report on an operation that already runs: equipment and tool checks were made at the start, and a report of work
/// already done is not refused because a tool reached its life limit while it ran. <paramref name="IsPreview"/> is
/// true when the check only looks ahead (the order readiness check before release): the operator is chosen later,
/// so a missing operator is not a problem yet.
/// </summary>
public sealed record OperationResourceContext(
    ProductionOrder Order,
    OrderOperation Operation,
    Guid? MachineId,
    Guid? OperatorId,
    bool IsStart = true,
    bool IsPreview = false);

/// <summary>
/// A check that the resources of an operation may be used: the maintenance module checks the machine's equipment
/// (not down, not under maintenance, calibration valid) and the required tools (calibration, life, status); the
/// workforce module checks the operator's qualification for the operation's skill. Production calls every
/// registered check before it starts an operation or records production, and refuses when any check reports a
/// problem. Without these modules there are no checks.
/// </summary>
public interface IOperationReadinessCheck
{
    /// <summary>Reasons the operation cannot run with these resources; empty when it can.</summary>
    Task<IReadOnlyList<string>> ProblemsAsync(
        OperationResourceContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Told when production is reported on an operation, before saving, so the tool usage counters are saved together
/// with the report. The maintenance module counts the use of the operation's tools and of the tools mounted on the
/// machine.
/// </summary>
public interface IOperationUsageRecorder
{
    Task ProductionReportedAsync(
        OperationResourceContext context,
        decimal reportedQuantity,
        CancellationToken cancellationToken = default);
}

/// <summary>A spare part taken from stock for a maintenance work order.</summary>
public sealed record SparePartIssue(
    Guid MaterialId,
    Guid? LotId,
    Guid StorageLocationId,
    decimal Quantity,
    Guid? PlantId,
    string WorkOrderNumber);

/// <summary>
/// Posts the stock issue of spare parts used on maintenance work orders. The maintenance module calls it before
/// saving, so the stock and the work order are saved together. Without the inventory module the use is only
/// recorded on the work order.
/// </summary>
public interface ISparePartStock
{
    /// <summary>True when stock is really posted (the inventory module is installed).</summary>
    bool PostsStock { get; }

    Task IssueAsync(SparePartIssue issue, CancellationToken cancellationToken = default);
}

/// <summary>Used when the inventory module is not installed: spare part use stays recorded on the work order only.</summary>
internal sealed class NoSparePartStock : ISparePartStock
{
    public bool PostsStock => false;

    public Task IssueAsync(SparePartIssue issue, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>A tool usage record as it is kept in the historical database.</summary>
public sealed record ArchivedToolUsage(
    Guid Id,
    Guid TenantId,
    Guid ToolId,
    decimal Quantity,
    decimal UsageCountAfter,
    Guid? ProductionOrderId,
    string? OrderNumber,
    Guid? OrderOperationId,
    int? OperationNumber,
    Guid? MachineId,
    Guid? OperatorId,
    DateTimeOffset RecordedAtUtc,
    string RecordedBy);

/// <summary>
/// Tool usage history in the historical database (ODS, connection string "MesArchive"). The live production
/// database (PDS) keeps recent usage; older records are moved here. Without a historical database the live database
/// keeps every record.
/// </summary>
public interface IToolUsageArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the records; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedToolUsage> usageRecords, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedToolUsage>> UsageAsync(
        Guid tenantId,
        Guid toolId,
        int maximumRows,
        CancellationToken cancellationToken = default);
}
