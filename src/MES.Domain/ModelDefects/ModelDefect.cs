using MES.Domain.Common;
using MES.Domain.Models3D;
using MES.Domain.Quality;

namespace MES.Domain.ModelDefects;

/// <summary>The facts of a defect when it is recorded on a model part.</summary>
public sealed record ModelDefectData(
    Guid Model3DId,
    string PartName,
    string? MarkerPosition,
    Guid? DefectCodeId,
    string DefectTypeCode,
    string? ReasonCode,
    DefectSeverity Severity,
    decimal Quantity,
    string? Notes,
    DateTimeOffset OccurredAtUtc,
    ComponentTargetKind? ComponentKind,
    string? ComponentCode,
    Guid? ProductionOrderId,
    string? ProductionOrderNumber,
    Guid? MaterialLotId,
    string? LotNumber,
    Guid? SerialUnitId,
    string? SerialNumber,
    Guid? InspectionLotId);

/// <summary>
/// A quality defect found on one part of a 3D model, with the place on the part (marker), the defect type and
/// reason, the severity and the context it was found in (order, lot, serial number, inspection lot). It can be
/// linked to a nonconformance report of the quality module.
/// <para>The part, the component and the numbers of the context are copied into the row, so that a defect stays
/// readable and countable when the model is replaced or the context record changes.</para>
/// </summary>
public class ModelDefect : TenantEntity
{
    private ModelDefect() { }

    public ModelDefect(string number, ModelDefectData data, string reportedBy)
    {
        Number = Guard.Code(number, "Defect number");
        Model3DId = data.Model3DId;
        PartName = Guard.Required(data.PartName, "Part name", 200);
        MarkerPosition = Vector3Text.Normalize(data.MarkerPosition, "Marker position");
        DefectCodeId = data.DefectCodeId;
        DefectTypeCode = Guard.Code(data.DefectTypeCode, "Defect type");
        ReasonCode = string.IsNullOrWhiteSpace(data.ReasonCode) ? null : Guard.Code(data.ReasonCode, "Reason code");
        Severity = data.Severity;
        if (data.Quantity <= 0 || data.Quantity > 1_000_000)
        {
            throw new DomainException("Quantity must be more than 0 and at most 1,000,000.");
        }
        Quantity = data.Quantity;
        Notes = Guard.Optional(data.Notes, "Notes", 2000);
        OccurredAtUtc = data.OccurredAtUtc;
        ComponentKind = data.ComponentKind;
        ComponentCode = data.ComponentCode;
        ProductionOrderId = data.ProductionOrderId;
        ProductionOrderNumber = data.ProductionOrderNumber;
        MaterialLotId = data.MaterialLotId;
        LotNumber = data.LotNumber;
        SerialUnitId = data.SerialUnitId;
        SerialNumber = data.SerialNumber;
        InspectionLotId = data.InspectionLotId;
        Status = ModelDefectStatus.Open;
        ReportedBy = reportedBy;
    }

    public string Number { get; private set; } = default!;
    public Guid Model3DId { get; private set; }
    public string PartName { get; private set; } = default!;

    /// <summary>Where on the model the defect was marked, as "x,y,z" in model units.</summary>
    public string? MarkerPosition { get; private set; }

    /// <summary>The entry of the quality defect catalog; the code is copied into <see cref="DefectTypeCode"/>.</summary>
    public Guid? DefectCodeId { get; private set; }
    public string DefectTypeCode { get; private set; } = default!;
    public string? ReasonCode { get; private set; }

    /// <summary>The entry of the shared reason-code catalog (null when only the code text is known).</summary>
    public Guid? ReasonCodeId { get; private set; }
    public DefectSeverity Severity { get; private set; }
    public decimal Quantity { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public ModelDefectStatus Status { get; private set; }
    public string ReportedBy { get; private set; } = default!;

    /// <summary>What the part was mapped to when the defect was recorded (null when the part is not mapped).</summary>
    public ComponentTargetKind? ComponentKind { get; private set; }
    public string? ComponentCode { get; private set; }

    public Guid? ProductionOrderId { get; private set; }
    public string? ProductionOrderNumber { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public string? LotNumber { get; private set; }
    public Guid? SerialUnitId { get; private set; }
    public string? SerialNumber { get; private set; }
    public Guid? InspectionLotId { get; private set; }

    public Guid? NonconformanceId { get; private set; }
    public string? NonconformanceNumber { get; private set; }

    public string? ResolutionComment { get; private set; }
    public string? ResolvedBy { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public bool HasPhoto { get; private set; }

    public void LinkNonconformance(Guid nonconformanceId, string nonconformanceNumber)
    {
        if (Status != ModelDefectStatus.Open)
        {
            throw new DomainException($"Defect {Number} is {Status}; a nonconformance can only be linked to an open defect.");
        }
        if (NonconformanceId is not null)
        {
            throw new DomainException($"Defect {Number} is already linked to nonconformance {NonconformanceNumber}.");
        }
        NonconformanceId = nonconformanceId;
        NonconformanceNumber = Guard.Code(nonconformanceNumber, "Nonconformance number");
    }

    public void AttachReasonCode(Guid? reasonCodeId)
    {
        ReasonCodeId = reasonCodeId;
    }

    public void MarkPhotoStored()
    {
        HasPhoto = true;
    }

    public void Resolve(string? comment, DateTimeOffset now, string actor)
    {
        if (Status != ModelDefectStatus.Open)
        {
            throw new DomainException($"Defect {Number} is {Status} and cannot be resolved.");
        }
        ResolutionComment = Guard.Required(comment, "Comment", 1000);
        ResolvedBy = actor;
        ResolvedAtUtc = now;
        Status = ModelDefectStatus.Resolved;
    }

    public void Cancel(string? reason, DateTimeOffset now, string actor)
    {
        if (Status != ModelDefectStatus.Open)
        {
            throw new DomainException($"Defect {Number} is {Status} and cannot be cancelled.");
        }
        ResolutionComment = Guard.Required(reason, "Reason", 1000);
        ResolvedBy = actor;
        ResolvedAtUtc = now;
        Status = ModelDefectStatus.Cancelled;
    }
}

/// <summary>The photo of a defect. Kept in a table of its own so that lists never read the bytes.</summary>
public class ModelDefectPhoto : TenantEntity
{
    public const int MaxBytes = 3 * 1024 * 1024;

    private ModelDefectPhoto() { }

    public ModelDefectPhoto(Guid modelDefectId, string contentType, byte[] bytes)
    {
        ModelDefectId = modelDefectId;
        Replace(contentType, bytes);
    }

    public Guid ModelDefectId { get; private set; }
    public string ContentType { get; private set; } = default!;
    public byte[] Bytes { get; private set; } = [];

    public void Replace(string contentType, byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes)
        {
            throw new DomainException($"The photo must be between 1 byte and {MaxBytes / 1024 / 1024} MB.");
        }
        ContentType = Guard.Required(contentType, "Content type", 50);
        Bytes = bytes;
    }
}
