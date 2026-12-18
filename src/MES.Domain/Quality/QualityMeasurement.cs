using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>Where a measurement belongs: the inspection lot characteristic or the order operation checkpoint.</summary>
public sealed record MeasurementContext(
    MeasurementSource Source,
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
    decimal? UpperLimit);

/// <summary>
/// One recorded quality value: a measured value (variable characteristic) or a pass / fail result (attribute).
/// Measurements are the raw data of statistical process control and of the operation checkpoints. They are written
/// once; a wrong value is not changed but marked invalid when its result is reset. Measurements are high volume:
/// those older than the live retention period move to the historical database (ODS).
/// </summary>
public class QualityMeasurement : Entity, ITenantScoped
{
    private QualityMeasurement() { }

    public QualityMeasurement(
        MeasurementContext context,
        int sampleNumber,
        decimal? value,
        bool? passed,
        string? serialNumber,
        Guid? defectCodeId,
        string? comment,
        DateTimeOffset now,
        string actor)
    {
        if (context.InspectionLotId is null && context.OrderOperationId is null)
        {
            throw new DomainException("A measurement belongs to an inspection lot or to an order operation.");
        }
        if (sampleNumber <= 0)
        {
            throw new DomainException("The sample number must be greater than zero.");
        }
        if (value is null && passed is null)
        {
            throw new DomainException("Record a measured value or a pass / fail result.");
        }
        Source = context.Source;
        MaterialId = context.MaterialId;
        PlantId = context.PlantId;
        InspectionLotId = context.InspectionLotId;
        InspectionResultId = context.InspectionResultId;
        InspectionCharacteristicId = context.InspectionCharacteristicId;
        ProductionOrderId = context.ProductionOrderId;
        OrderOperationId = context.OrderOperationId;
        QualityCheckpointId = context.QualityCheckpointId;
        MachineId = context.MachineId;
        CharacteristicName = Guard.Required(context.CharacteristicName, "Characteristic");
        LowerLimit = context.LowerLimit;
        UpperLimit = context.UpperLimit;
        SampleNumber = sampleNumber;
        Value = value;
        if (value is { } measuredValue)
        {
            IsConforming = SpecificationLimits.IsWithin(measuredValue, context.LowerLimit, context.UpperLimit);
        }
        else
        {
            IsConforming = passed!.Value;
        }
        SerialNumber = Guard.Optional(serialNumber, "Serial number", 50);
        DefectCodeId = IsConforming ? null : defectCodeId;
        Comment = Guard.Optional(comment, "Comment", 500);
        IsValid = true;
        RecordedAtUtc = now;
        RecordedBy = actor;
    }

    public Guid TenantId { get; set; }
    public MeasurementSource Source { get; private set; }
    public Guid? MaterialId { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? InspectionLotId { get; private set; }
    public Guid? InspectionResultId { get; private set; }
    /// <summary>The plan characteristic (stable across inspection lots, used to chart a characteristic over time).</summary>
    public Guid? InspectionCharacteristicId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? OrderOperationId { get; private set; }
    /// <summary>The routing quality checkpoint (stable across orders, used to chart it over time).</summary>
    public Guid? QualityCheckpointId { get; private set; }
    public Guid? MachineId { get; private set; }
    public string CharacteristicName { get; private set; } = default!;
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }
    /// <summary>Position in the sample (1, 2, 3 ...), or the running count of checkpoint recordings.</summary>
    public int SampleNumber { get; private set; }
    public decimal? Value { get; private set; }
    public bool IsConforming { get; private set; }
    public string? SerialNumber { get; private set; }
    public Guid? DefectCodeId { get; private set; }
    public string? Comment { get; private set; }
    /// <summary>False once the result it belongs to was reset; kept for the audit, left out of SPC.</summary>
    public bool IsValid { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = default!;

    public void Invalidate()
    {
        IsValid = false;
    }
}
