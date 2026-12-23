namespace MES.Application.Abstractions;

/// <summary>
/// A finished production order as it is kept in the historical database (enum values as text). The header columns
/// make the archive searchable; <see cref="SnapshotJson"/> holds the complete order (operations, components,
/// confirmations and history) as it was when it was archived.
/// </summary>
public sealed record ArchivedProductionOrder(
    Guid Id,
    Guid TenantId,
    string Number,
    string Type,
    string Status,
    string ProductCode,
    string ProductName,
    string PlantCode,
    decimal Quantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    string? ExternalReference,
    string? BatchNumber,
    int Priority,
    DateTimeOffset? DueDate,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    DateTimeOffset FinishedAtUtc,
    string SnapshotJson);

/// <summary>Filter and paging of a query on archived production orders.</summary>
public sealed record ArchivedProductionOrderQuery(
    Guid TenantId,
    string? Search,
    DateTimeOffset? FinishedFromUtc,
    DateTimeOffset? FinishedToUtc,
    int Skip,
    int Take);

/// <summary>One page of archived production orders and the number of orders that match the filter.</summary>
public sealed record ArchivedProductionOrderPage(IReadOnlyList<ArchivedProductionOrder> Orders, int Total);

/// <summary>
/// Finished production orders in the historical database (ODS, connection string "MesArchive"). The live database
/// (PDS) keeps the order row itself, because stock lots, genealogy and quality records refer to it, but the full
/// order (operations, components, confirmations and history) can be read from the archive years later. Without a
/// historical database nothing is archived.
/// </summary>
public interface IProductionOrderArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the order. An order that was archived before (same id) is replaced, so a retry is safe.</summary>
    Task ArchiveAsync(ArchivedProductionOrder order, CancellationToken cancellationToken = default);

    Task<ArchivedProductionOrder?> GetAsync(Guid tenantId, Guid orderId, CancellationToken cancellationToken = default);

    Task<ArchivedProductionOrderPage> ListAsync(
        ArchivedProductionOrderQuery query,
        CancellationToken cancellationToken = default);
}
