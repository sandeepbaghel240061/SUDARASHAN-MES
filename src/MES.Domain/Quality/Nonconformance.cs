using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>The facts of a nonconformance when it is reported.</summary>
public sealed record NonconformanceData(
    string Title,
    string? Description,
    NonconformanceSource Source,
    DefectSeverity Severity,
    Guid? DefectCodeId,
    Guid? PlantId,
    Guid? MaterialId,
    Guid? MaterialLotId,
    Guid? SerialUnitId,
    Guid? ProductionOrderId,
    Guid? OrderOperationId,
    Guid? InspectionLotId,
    Guid? QualityCheckpointId,
    Guid? SupplierId,
    Guid? CustomerId,
    decimal? AffectedQuantity,
    string? ContainmentAction);

/// <summary>
/// A nonconformance report (NCR): a product, material or process that does not meet its requirement. It records
/// what was found and where, the containment, the disposition of the material (material review board decision)
/// and the link to a corrective action (CAPA) when the cause must be removed.
/// <para>Status: Open → Dispositioned → Closed. An open report can be cancelled with a reason.</para>
/// </summary>
public class Nonconformance : TenantEntity
{
    private Nonconformance() { }

    public Nonconformance(string number, NonconformanceData data, DateTimeOffset now, string actor)
    {
        Number = Guard.Code(number, "Nonconformance number");
        Title = Guard.Required(data.Title, "Title");
        Description = Guard.Optional(data.Description, "Description", 4000);
        Source = data.Source;
        Severity = data.Severity;
        DefectCodeId = data.DefectCodeId;
        PlantId = data.PlantId;
        MaterialId = data.MaterialId;
        MaterialLotId = data.MaterialLotId;
        SerialUnitId = data.SerialUnitId;
        ProductionOrderId = data.ProductionOrderId;
        OrderOperationId = data.OrderOperationId;
        InspectionLotId = data.InspectionLotId;
        QualityCheckpointId = data.QualityCheckpointId;
        SupplierId = data.SupplierId;
        CustomerId = data.CustomerId;
        if (data.AffectedQuantity is { } affectedQuantity)
        {
            AffectedQuantity = Guard.NonNegative(affectedQuantity, "Affected quantity");
        }
        ContainmentAction = Guard.Optional(data.ContainmentAction, "Containment action", 2000);
        if (MaterialLotId is not null && MaterialId is null)
        {
            throw new DomainException("A nonconformance on a lot needs the lot's material.");
        }
        Status = NonconformanceStatus.Open;
        ReportedAtUtc = now;
        ReportedBy = actor;
    }

    public string Number { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public NonconformanceSource Source { get; private set; }
    public DefectSeverity Severity { get; private set; }
    public Guid? DefectCodeId { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? MaterialId { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public Guid? SerialUnitId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? OrderOperationId { get; private set; }
    public Guid? InspectionLotId { get; private set; }
    public Guid? QualityCheckpointId { get; private set; }
    public Guid? SupplierId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public decimal? AffectedQuantity { get; private set; }
    /// <summary>The entry of the shared reason catalog that explains the nonconformance (all modules use the same catalog).</summary>
    public Guid? ReasonCodeId { get; private set; }
    /// <summary>Immediate action that protects the customer (for example "lot blocked, line stock sorted").</summary>
    public string? ContainmentAction { get; private set; }
    public NonconformanceStatus Status { get; private set; }
    public DateTimeOffset ReportedAtUtc { get; private set; }
    public string ReportedBy { get; private set; } = default!;
    public NonconformanceDisposition? Disposition { get; private set; }
    public string? DispositionReason { get; private set; }
    public string? DispositionedBy { get; private set; }
    public DateTimeOffset? DispositionedAtUtc { get; private set; }
    public string? ClosingComment { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    /// <summary>The CAPA that removes the cause.</summary>
    public Guid? CorrectiveActionId { get; private set; }

    public void LinkReasonCode(Guid? reasonCodeId)
    {
        ReasonCodeId = reasonCodeId;
    }

    public bool IsFinished => Status is NonconformanceStatus.Closed or NonconformanceStatus.Cancelled;

    /// <summary>Critical and major nonconformances need a CAPA before they can be closed.</summary>
    public bool RequiresCorrectiveAction => Severity is DefectSeverity.Critical or DefectSeverity.Major;

    public void UpdateInvestigation(
        string title,
        string? description,
        DefectSeverity severity,
        Guid? defectCodeId,
        decimal? affectedQuantity,
        string? containmentAction)
    {
        if (Status != NonconformanceStatus.Open)
        {
            throw new DomainException($"Nonconformance {Number} is {Status} and cannot be changed.");
        }
        Title = Guard.Required(title, "Title");
        Description = Guard.Optional(description, "Description", 4000);
        Severity = severity;
        DefectCodeId = defectCodeId;
        if (affectedQuantity is { } quantity)
        {
            AffectedQuantity = Guard.NonNegative(quantity, "Affected quantity");
        }
        else
        {
            AffectedQuantity = null;
        }
        ContainmentAction = Guard.Optional(containmentAction, "Containment action", 2000);
    }

    /// <summary>The material review board decision on the nonconforming material.</summary>
    public void Dispose(NonconformanceDisposition disposition, string? reason, DateTimeOffset now, string actor)
    {
        if (Status != NonconformanceStatus.Open)
        {
            throw new DomainException($"Nonconformance {Number} is {Status}; it cannot be dispositioned again.");
        }
        Disposition = disposition;
        DispositionReason = Guard.Required(reason, "Disposition reason", 1000);
        DispositionedBy = actor;
        DispositionedAtUtc = now;
        Status = NonconformanceStatus.Dispositioned;
    }

    public void LinkCorrectiveAction(Guid correctiveActionId)
    {
        if (IsFinished)
        {
            throw new DomainException($"Nonconformance {Number} is {Status}.");
        }
        CorrectiveActionId = correctiveActionId;
    }

    /// <summary>
    /// Closes the report once the disposition is carried out. Critical and major reports need a linked CAPA.
    /// </summary>
    public void Close(string? comment, DateTimeOffset now, string actor)
    {
        if (Status != NonconformanceStatus.Dispositioned)
        {
            throw new DomainException($"Nonconformance {Number} needs a disposition before it can be closed.");
        }
        if (RequiresCorrectiveAction && CorrectiveActionId is null)
        {
            throw new DomainException(
                $"Nonconformance {Number} is {Severity}; link a corrective action (CAPA) before closing it.");
        }
        ClosingComment = Guard.Required(comment, "Closing comment", 1000);
        ClosedBy = actor;
        ClosedAtUtc = now;
        Status = NonconformanceStatus.Closed;
    }

    public void Cancel(string? reason, DateTimeOffset now, string actor)
    {
        if (Status != NonconformanceStatus.Open)
        {
            throw new DomainException($"Only an open nonconformance can be cancelled; {Number} is {Status}.");
        }
        ClosingComment = Guard.Required(reason, "Reason", 1000);
        ClosedBy = actor;
        ClosedAtUtc = now;
        Status = NonconformanceStatus.Cancelled;
    }
}
