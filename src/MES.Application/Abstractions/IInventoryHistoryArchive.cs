namespace MES.Application.Abstractions;

/// <summary>A stock movement as it is kept in the historical database (enum values as text).</summary>
public sealed record ArchivedInventoryMovement(
    Guid Id,
    Guid TenantId,
    string Type,
    Guid PlantId,
    Guid MaterialId,
    Guid? LotId,
    Guid? SerialUnitId,
    Guid? FromLocationId,
    Guid? ToLocationId,
    decimal Quantity,
    Guid UomId,
    Guid? ProductionOrderId,
    Guid? OrderComponentId,
    int? OperationNumber,
    string? Reason,
    string? Reference,
    DateTimeOffset PostedAtUtc,
    string PostedBy);

/// <summary>Filter for a stock movement history query (live and archived movements).</summary>
public sealed record InventoryMovementQuery(
    Guid TenantId,
    Guid? MaterialId,
    Guid? LotId,
    Guid? SerialUnitId,
    Guid? StorageLocationId,
    Guid? ProductionOrderId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int MaximumRows);

/// <summary>
/// Stock movements in the historical database (ODS, connection string "MesArchive"). The live production database
/// (PDS) keeps recent movements; older ones are moved here. Without a historical database the live database keeps
/// every movement (the stock ledger is never deleted).
/// </summary>
public interface IInventoryHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the movements to the archive. Movements already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedInventoryMovement> movements, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedInventoryMovement>> MovementsAsync(
        InventoryMovementQuery query,
        CancellationToken cancellationToken = default);
}
