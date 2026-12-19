using MES.Domain.Inventory;
using MES.Domain.Production;

namespace MES.Application.Abstractions;

/// <summary>A quantity booked into stock under a lot by a goods receipt or a production output receipt.</summary>
public sealed record LotReceipt(
    MaterialLot Lot,
    decimal BaseQuantity,
    Guid PlantId,
    Guid? SupplierId,
    Guid? ProductionOrderId,
    string? Reference);

/// <summary>
/// Lets the quality module create inspection lots when material arrives in quarantine. The inventory module calls
/// it after a receipt and before saving, so the stock, the lot and the inspection lot are saved together. Without
/// the quality module nothing happens.
/// </summary>
public interface IQualityInspectionRequests
{
    Task LotReceivedAsync(LotReceipt receipt, CancellationToken cancellationToken = default);
}

/// <summary>
/// Quality gate of production execution: refuses to finish an operation while a blocking quality checkpoint of its
/// routing operation has no passing result. The production module calls it before an operation is completed.
/// </summary>
public interface IOperationQualityGate
{
    Task EnsureOperationCanFinishAsync(
        ProductionOrder order,
        OrderOperation operation,
        CancellationToken cancellationToken = default);
}

/// <summary>Used when the quality module is not installed.</summary>
internal sealed class NoQualityInspectionRequests : IQualityInspectionRequests
{
    public Task LotReceivedAsync(LotReceipt receipt, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>Used when the quality module is not installed: checkpoints do not block completion.</summary>
internal sealed class NoOperationQualityGate : IOperationQualityGate
{
    public Task EnsureOperationCanFinishAsync(
        ProductionOrder order,
        OrderOperation operation,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>A quality measurement as it is kept in the historical database (enum values as text).</summary>
public sealed record ArchivedQualityMeasurement(
    Guid Id,
    Guid TenantId,
    string Source,
    Guid? MaterialId,
    Guid? PlantId,
    Guid? InspectionLotId,
    Guid? InspectionResultId,
    Guid? InspectionCharacteristicId,
    Guid? ProductionOrderId,
    Guid? OrderOperationId,
    Guid? QualityCheckpointId,
    Guid? MachineId,
    string CharacteristicName,
    decimal? LowerLimit,
    decimal? UpperLimit,
    int SampleNumber,
    decimal? Value,
    bool IsConforming,
    string? SerialNumber,
    Guid? DefectCodeId,
    string? Comment,
    bool IsValid,
    DateTimeOffset RecordedAtUtc,
    string RecordedBy);

/// <summary>Filter for a quality measurement history query (live and archived).</summary>
public sealed record QualityMeasurementQuery(
    Guid TenantId,
    Guid? InspectionCharacteristicId,
    Guid? QualityCheckpointId,
    Guid? InspectionLotId,
    Guid? OrderOperationId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    bool ValidOnly,
    int MaximumRows);

/// <summary>
/// Quality measurements in the historical database (ODS, connection string "MesArchive"). The live production
/// database (PDS) keeps recent measurements; older ones are moved here for SPC history and reporting. Without a
/// historical database the live database keeps every measurement.
/// </summary>
public interface IQualityHistoryArchive
{
    bool IsConfigured { get; }

    /// <summary>Writes the measurements; ones already archived (same id) are skipped, so a retry is safe.</summary>
    Task ArchiveAsync(IReadOnlyList<ArchivedQualityMeasurement> measurements, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArchivedQualityMeasurement>> MeasurementsAsync(
        QualityMeasurementQuery query,
        CancellationToken cancellationToken = default);
}
