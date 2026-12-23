using MES.Domain.Common;

namespace MES.Domain.Maintenance;

/// <summary>One calibration point as measured: the reference value, the tolerance and the readings before and after adjustment.</summary>
public sealed record CalibrationPointData(
    string Description,
    decimal NominalValue,
    decimal Tolerance,
    string? Unit,
    decimal AsFoundValue,
    decimal? AsLeftValue);

/// <summary>Header of a calibration record.</summary>
public sealed record CalibrationData(
    DateOnly CalibratedOn,
    string PerformedBy,
    string? ExternalLaboratory,
    string? CertificateNumber,
    string? ReferenceStandard,
    string? Notes,
    Guid? MaintenanceWorkOrderId);

/// <summary>
/// The result of calibrating one equipment item (gauge, measuring device, test station) or one tool (torque
/// wrench, nut runner) against a reference standard. Each point is read as found and, when adjusted, as left. The
/// overall result follows from the points: <see cref="CalibrationResult.Pass"/> when everything was in tolerance as
/// found, <see cref="CalibrationResult.PassAfterAdjustment"/> when something had drifted but was corrected, and
/// <see cref="CalibrationResult.Fail"/> when a point is still out of tolerance. Records are written once and are
/// never changed: a wrong record is corrected by a new calibration.
/// </summary>
public class CalibrationRecord : TenantEntity
{
    private readonly List<CalibrationPoint> _points = [];

    private CalibrationRecord() { }

    public CalibrationRecord(
        string number,
        MaintenanceTarget target,
        CalibrationData calibrationData,
        IReadOnlyList<CalibrationPointData> points,
        int? intervalDays,
        DateOnly today,
        DateTimeOffset recordedAtUtc,
        string recordedBy)
    {
        target.EnsureValid();
        if (points.Count == 0)
        {
            throw new DomainException("A calibration needs at least one measured point.");
        }
        if (calibrationData.CalibratedOn > today)
        {
            throw new DomainException("The calibration date cannot be in the future.");
        }
        Number = Guard.Required(number, "Number", 30);
        EquipmentId = target.EquipmentId;
        ToolId = target.ToolId;
        CalibratedOn = calibrationData.CalibratedOn;
        PerformedBy = Guard.Required(calibrationData.PerformedBy, "Performed by", 256);
        ExternalLaboratory = Guard.Optional(calibrationData.ExternalLaboratory, "External laboratory", 200);
        CertificateNumber = Guard.Optional(calibrationData.CertificateNumber, "Certificate number", 100);
        ReferenceStandard = Guard.Optional(calibrationData.ReferenceStandard, "Reference standard", 200);
        Notes = Guard.Optional(calibrationData.Notes, "Notes", 2000);
        MaintenanceWorkOrderId = calibrationData.MaintenanceWorkOrderId;
        RecordedAtUtc = recordedAtUtc;
        RecordedBy = Guard.Required(recordedBy, "Recorded by", 256);
        var sequence = 1;
        foreach (var point in points)
        {
            _points.Add(new CalibrationPoint(Id, sequence, point));
            sequence++;
        }
        Result = Evaluate(_points);
        if (intervalDays is { } days && days > 0 && Result != CalibrationResult.Fail)
        {
            NextDueOn = CalibratedOn.AddDays(days);
        }
    }

    public string Number { get; private set; } = default!;
    public Guid? EquipmentId { get; private set; }
    public Guid? ToolId { get; private set; }
    public DateOnly CalibratedOn { get; private set; }
    public string PerformedBy { get; private set; } = default!;
    public string? ExternalLaboratory { get; private set; }
    public string? CertificateNumber { get; private set; }
    public string? ReferenceStandard { get; private set; }
    public string? Notes { get; private set; }
    public Guid? MaintenanceWorkOrderId { get; private set; }
    public CalibrationResult Result { get; private set; }
    /// <summary>Next calibration due date. Null after a failed calibration (the device stays blocked).</summary>
    public DateOnly? NextDueOn { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = default!;

    public IReadOnlyCollection<CalibrationPoint> Points => _points;

    /// <summary>True when the device was out of tolerance as found: product checked with it may be affected.</summary>
    public bool WasFoundOutOfTolerance => _points.Any(point => !point.IsAsFoundInTolerance);

    public static CalibrationResult Evaluate(IReadOnlyCollection<CalibrationPoint> points)
    {
        if (points.Any(point => !point.IsAsLeftInTolerance))
        {
            return CalibrationResult.Fail;
        }
        if (points.Any(point => !point.IsAsFoundInTolerance))
        {
            return CalibrationResult.PassAfterAdjustment;
        }
        return CalibrationResult.Pass;
    }
}

public class CalibrationPoint : Entity
{
    private CalibrationPoint() { }

    internal CalibrationPoint(Guid calibrationRecordId, int sequence, CalibrationPointData pointData)
    {
        if (pointData.Tolerance < 0)
        {
            throw new DomainException("A calibration tolerance cannot be negative.");
        }
        CalibrationRecordId = calibrationRecordId;
        Sequence = sequence;
        Description = Guard.Required(pointData.Description, "Point description", 200);
        NominalValue = pointData.NominalValue;
        Tolerance = pointData.Tolerance;
        Unit = Guard.Optional(pointData.Unit, "Unit", 30);
        AsFoundValue = pointData.AsFoundValue;
        AsLeftValue = pointData.AsLeftValue;
        IsAsFoundInTolerance = IsInTolerance(AsFoundValue);
        // Without an adjustment the device is left as it was found.
        IsAsLeftInTolerance = IsInTolerance(AsLeftValue ?? AsFoundValue);
    }

    public Guid CalibrationRecordId { get; private set; }
    public int Sequence { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal NominalValue { get; private set; }
    /// <summary>Allowed deviation from the nominal value, in either direction.</summary>
    public decimal Tolerance { get; private set; }
    public string? Unit { get; private set; }
    public decimal AsFoundValue { get; private set; }
    /// <summary>Reading after adjustment; null when nothing was adjusted.</summary>
    public decimal? AsLeftValue { get; private set; }
    public bool IsAsFoundInTolerance { get; private set; }
    public bool IsAsLeftInTolerance { get; private set; }

    public decimal AsFoundDeviation => AsFoundValue - NominalValue;

    private bool IsInTolerance(decimal value)
    {
        return Math.Abs(value - NominalValue) <= Tolerance;
    }
}
