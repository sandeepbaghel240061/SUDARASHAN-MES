using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>What an inspection lot inspects, and where it came from.</summary>
public sealed record InspectionLotSubject(
    InspectionType InspectionType,
    Guid MaterialId,
    Guid? PlantId,
    Guid? MaterialLotId,
    Guid? ProductionOrderId,
    Guid? SupplierId,
    decimal LotQuantity,
    Guid? UomId,
    string? Reference);

/// <summary>A characteristic copied into an inspection lot, with its sample size and acceptance number.</summary>
public sealed record PlannedCharacteristic(
    Guid? InspectionCharacteristicId,
    InspectionCharacteristicData Characteristic,
    SampleSpecification Sample);

/// <summary>
/// An inspection lot (inspection order): the request to inspect a quantity of one material against an inspection
/// plan, its recorded results and the usage decision that releases or rejects the material lot. The plan's
/// characteristics are copied in when the lot is created, so later plan changes do not alter past inspections.
/// <para>
/// Status: Open → InProgress (first result) → ResultsRecorded (every characteristic has a result) → Decided.
/// Open, InProgress and ResultsRecorded lots can be cancelled with a reason.
/// </para>
/// </summary>
public class InspectionLot : TenantEntity
{
    private readonly List<InspectionResult> _results = [];

    private InspectionLot() { }

    public InspectionLot(
        string number,
        InspectionLotSubject subject,
        Guid? inspectionPlanId,
        string? planCode,
        int? planVersion,
        IReadOnlyList<PlannedCharacteristic> characteristics,
        DateTimeOffset now,
        string actor)
    {
        Number = Guard.Code(number, "Inspection lot number");
        if (subject.MaterialId == Guid.Empty)
        {
            throw new DomainException("An inspection lot needs a material.");
        }
        Guard.Positive(subject.LotQuantity, "Lot quantity");
        if (characteristics.Count == 0)
        {
            throw new DomainException("An inspection lot needs at least one characteristic to inspect.");
        }
        InspectionType = subject.InspectionType;
        MaterialId = subject.MaterialId;
        PlantId = subject.PlantId;
        MaterialLotId = subject.MaterialLotId;
        ProductionOrderId = subject.ProductionOrderId;
        SupplierId = subject.SupplierId;
        LotQuantity = subject.LotQuantity;
        UomId = subject.UomId;
        Reference = Guard.Optional(subject.Reference, "Reference", 100);
        InspectionPlanId = inspectionPlanId;
        PlanCode = planCode;
        PlanVersion = planVersion;
        Status = InspectionLotStatus.Open;
        CreatedOnUtc = now;
        CreatedByName = actor;
        var sequenceNumbers = new HashSet<int>();
        var nextSequence = 10;
        foreach (var plannedCharacteristic in characteristics)
        {
            var sequence = plannedCharacteristic.Characteristic.Sequence ?? nextSequence;
            if (!sequenceNumbers.Add(sequence))
            {
                throw new DomainException($"Characteristic {sequence} appears twice in the inspection lot.");
            }
            nextSequence = sequence + 10;
            _results.Add(new InspectionResult(Id, sequence, plannedCharacteristic));
        }
    }

    public string Number { get; private set; } = default!;
    public InspectionType InspectionType { get; private set; }
    public Guid MaterialId { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? SupplierId { get; private set; }
    /// <summary>Quantity to be judged (in the material's base unit).</summary>
    public decimal LotQuantity { get; private set; }
    public Guid? UomId { get; private set; }
    /// <summary>Delivery note, order number or other source document.</summary>
    public string? Reference { get; private set; }
    public Guid? InspectionPlanId { get; private set; }
    public string? PlanCode { get; private set; }
    public int? PlanVersion { get; private set; }
    public InspectionLotStatus Status { get; private set; }
    public DateTimeOffset CreatedOnUtc { get; private set; }
    public string CreatedByName { get; private set; } = default!;
    /// <summary>Overall result once every characteristic has a result.</summary>
    public InspectionVerdict? Verdict { get; private set; }
    public UsageDecision? Decision { get; private set; }
    public string? DecisionReason { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    /// <summary>The nonconformance report opened for a rejected lot, or that covers an accepted deviation.</summary>
    public Guid? NonconformanceId { get; private set; }
    public string? CancelReason { get; private set; }
    public IReadOnlyCollection<InspectionResult> Results => _results;

    public bool IsFinished => Status is InspectionLotStatus.Decided or InspectionLotStatus.Cancelled;

    public InspectionResult GetResult(Guid resultId)
    {
        var result = _results.FirstOrDefault(existing => existing.Id == resultId);
        if (result is null)
        {
            throw new DomainException("Characteristic not found in this inspection lot.");
        }
        return result;
    }

    /// <summary>Adds received quantity to an inspection lot that has no result yet (a second delivery of the same lot).</summary>
    public void AddLotQuantity(decimal quantity, Func<InspectionResult, SampleSpecification> resample)
    {
        Guard.Positive(quantity, "Quantity");
        if (Status != InspectionLotStatus.Open)
        {
            throw new DomainException($"Inspection lot {Number} has results already; inspect the new quantity separately.");
        }
        LotQuantity = LotQuantity + quantity;
        foreach (var result in _results)
        {
            result.ChangeSample(resample(result));
        }
    }

    /// <summary>
    /// Records the measured values of a variable characteristic. A value outside the specification limits makes
    /// its unit defective; the characteristic passes while defective units do not exceed the acceptance number.
    /// </summary>
    public InspectionResult RecordMeasurements(
        Guid resultId,
        IReadOnlyList<decimal> values,
        Guid? defectCodeId,
        string? comment,
        DateTimeOffset now,
        string actor)
    {
        EnsureRecordable();
        var result = GetResult(resultId);
        result.RecordMeasurements(values, defectCodeId, comment, now, actor);
        AfterResultChanged();
        return result;
    }

    /// <summary>Records the number of inspected and defective units of an attribute or visual characteristic.</summary>
    public InspectionResult RecordAttribute(
        Guid resultId,
        int inspectedCount,
        int defectiveCount,
        Guid? defectCodeId,
        string? comment,
        DateTimeOffset now,
        string actor)
    {
        EnsureRecordable();
        var result = GetResult(resultId);
        result.RecordAttribute(inspectedCount, defectiveCount, defectCodeId, comment, now, actor);
        AfterResultChanged();
        return result;
    }

    /// <summary>Clears a recorded result so it can be recorded again (for example after a gauge error). A reason is required.</summary>
    public InspectionResult ResetResult(Guid resultId, string? reason, string actor)
    {
        EnsureRecordable();
        var result = GetResult(resultId);
        result.Reset(reason, actor);
        AfterResultChanged();
        return result;
    }

    /// <summary>
    /// The usage decision. Accept needs every mandatory characteristic recorded and passed; a lot that failed can
    /// only be accepted with a deviation (and a reason). Reject is possible at any time before the decision.
    /// </summary>
    public void Decide(UsageDecision decision, string? reason, DateTimeOffset now, string actor)
    {
        if (IsFinished)
        {
            throw new DomainException($"Inspection lot {Number} is {Status}.");
        }
        var missingMandatory = _results
            .Where(result => result.IsMandatory && result.Verdict is null)
            .Select(result => result.Name)
            .ToList();
        switch (decision)
        {
            case UsageDecision.Accept:
                if (missingMandatory.Count > 0)
                {
                    throw new DomainException(
                        $"Record the mandatory characteristics first: {string.Join(", ", missingMandatory)}.");
                }
                if (_results.Any(result => result.Verdict == InspectionVerdict.Fail))
                {
                    throw new DomainException(
                        $"Inspection lot {Number} has failed characteristics. Reject it, or accept it with a deviation.");
                }
                DecisionReason = Guard.Optional(reason, "Reason", 1000);
                break;
            case UsageDecision.AcceptWithDeviation:
                if (missingMandatory.Count > 0)
                {
                    throw new DomainException(
                        $"Record the mandatory characteristics first: {string.Join(", ", missingMandatory)}.");
                }
                DecisionReason = Guard.Required(reason, "Deviation reason", 1000);
                break;
            case UsageDecision.Reject:
                DecisionReason = Guard.Required(reason, "Reason", 1000);
                break;
            default:
                throw new DomainException($"Usage decision {decision} is not supported.");
        }
        Decision = decision;
        DecidedBy = actor;
        DecidedAtUtc = now;
        Status = InspectionLotStatus.Decided;
        Verdict = CalculateVerdict();
    }

    public void LinkNonconformance(Guid nonconformanceId)
    {
        NonconformanceId = nonconformanceId;
    }

    public void Cancel(string? reason)
    {
        if (IsFinished)
        {
            throw new DomainException($"Inspection lot {Number} is {Status}.");
        }
        CancelReason = Guard.Required(reason, "Reason", 500);
        Status = InspectionLotStatus.Cancelled;
    }

    private void EnsureRecordable()
    {
        if (IsFinished)
        {
            throw new DomainException($"Inspection lot {Number} is {Status}; results can no longer be changed.");
        }
    }

    private void AfterResultChanged()
    {
        var recordedCount = _results.Count(result => result.Verdict is not null);
        if (recordedCount == 0)
        {
            Status = InspectionLotStatus.Open;
            Verdict = null;
            return;
        }
        if (recordedCount == _results.Count)
        {
            Status = InspectionLotStatus.ResultsRecorded;
            Verdict = CalculateVerdict();
            return;
        }
        Status = InspectionLotStatus.InProgress;
        Verdict = null;
    }

    private InspectionVerdict? CalculateVerdict()
    {
        if (_results.Any(result => result.Verdict == InspectionVerdict.Fail))
        {
            return InspectionVerdict.Fail;
        }
        var allMandatoryPassed = _results
            .Where(result => result.IsMandatory)
            .All(result => result.Verdict == InspectionVerdict.Pass);
        if (allMandatoryPassed)
        {
            return InspectionVerdict.Pass;
        }
        return null;
    }
}

/// <summary>
/// One characteristic of an inspection lot: a copy of the plan characteristic with the sample to take, and the
/// recorded result (summary of the measurements, defective count and verdict). Individual measured values are kept
/// as <see cref="QualityMeasurement"/> rows for statistical process control.
/// </summary>
public class InspectionResult : Entity
{
    private InspectionResult() { }

    internal InspectionResult(Guid inspectionLotId, int sequence, PlannedCharacteristic planned)
    {
        var data = planned.Characteristic;
        SpecificationLimits.Validate(data.Type, data.NominalValue, data.LowerLimit, data.UpperLimit);
        InspectionLotId = inspectionLotId;
        InspectionCharacteristicId = planned.InspectionCharacteristicId;
        Sequence = sequence;
        Name = Guard.Required(data.Name, "Characteristic");
        Type = data.Type;
        NominalValue = data.NominalValue;
        LowerLimit = data.LowerLimit;
        UpperLimit = data.UpperLimit;
        UomId = data.UomId;
        Severity = data.Severity;
        IsMandatory = data.IsMandatory;
        IsSpcRelevant = data.IsSpcRelevant;
        InspectionMethod = data.InspectionMethod;
        Instructions = data.Instructions;
        ChangeSample(planned.Sample);
    }

    public Guid InspectionLotId { get; private set; }
    public Guid? InspectionCharacteristicId { get; private set; }
    public int Sequence { get; private set; }
    public string Name { get; private set; } = default!;
    public CharacteristicType Type { get; private set; }
    public decimal? NominalValue { get; private set; }
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }
    public Guid? UomId { get; private set; }
    public DefectSeverity Severity { get; private set; }
    public bool IsMandatory { get; private set; }
    public bool IsSpcRelevant { get; private set; }
    public string? InspectionMethod { get; private set; }
    public string? Instructions { get; private set; }
    public int SampleSize { get; private set; }
    public int AcceptanceNumber { get; private set; }

    public int InspectedCount { get; private set; }
    public int DefectiveCount { get; private set; }
    public decimal? MeanValue { get; private set; }
    public decimal? MinimumValue { get; private set; }
    public decimal? MaximumValue { get; private set; }
    public InspectionVerdict? Verdict { get; private set; }
    public Guid? DefectCodeId { get; private set; }
    public string? Comment { get; private set; }
    public string? RecordedBy { get; private set; }
    public DateTimeOffset? RecordedAtUtc { get; private set; }
    /// <summary>How many times the result was reset; measurements of earlier rounds are kept but marked invalid.</summary>
    public int ResetCount { get; private set; }
    public string? LastResetReason { get; private set; }

    internal void ChangeSample(SampleSpecification sample)
    {
        if (sample.SampleSize <= 0)
        {
            throw new DomainException("The sample size must be greater than zero.");
        }
        SampleSize = sample.SampleSize;
        // Critical characteristics accept no defective unit, whatever the sampling plan says.
        AcceptanceNumber = Severity == DefectSeverity.Critical ? 0 : Math.Max(0, sample.AcceptanceNumber);
    }

    public bool IsWithinLimits(decimal value)
    {
        return SpecificationLimits.IsWithin(value, LowerLimit, UpperLimit);
    }

    internal void RecordMeasurements(
        IReadOnlyList<decimal> values,
        Guid? defectCodeId,
        string? comment,
        DateTimeOffset now,
        string actor)
    {
        if (Type != CharacteristicType.Variable)
        {
            throw new DomainException($"{Name} is a pass / fail characteristic; record the defective count instead.");
        }
        EnsureNotRecorded();
        if (values.Count < SampleSize)
        {
            throw new DomainException($"{Name} needs {SampleSize} measured values; {values.Count} were given.");
        }
        var defectiveCount = values.Count(value => !IsWithinLimits(value));
        InspectedCount = values.Count;
        DefectiveCount = defectiveCount;
        MeanValue = Math.Round(values.Average(), 6);
        MinimumValue = values.Min();
        MaximumValue = values.Max();
        Complete(defectCodeId, comment, now, actor);
    }

    internal void RecordAttribute(
        int inspectedCount,
        int defectiveCount,
        Guid? defectCodeId,
        string? comment,
        DateTimeOffset now,
        string actor)
    {
        if (Type == CharacteristicType.Variable)
        {
            throw new DomainException($"{Name} is a measured characteristic; record the measured values instead.");
        }
        EnsureNotRecorded();
        if (inspectedCount < SampleSize)
        {
            throw new DomainException($"{Name} needs {SampleSize} inspected units; {inspectedCount} were given.");
        }
        if (defectiveCount < 0 || defectiveCount > inspectedCount)
        {
            throw new DomainException("The defective count must be between 0 and the inspected count.");
        }
        InspectedCount = inspectedCount;
        DefectiveCount = defectiveCount;
        MeanValue = null;
        MinimumValue = null;
        MaximumValue = null;
        Complete(defectCodeId, comment, now, actor);
    }

    internal void Reset(string? reason, string actor)
    {
        if (Verdict is null)
        {
            throw new DomainException($"{Name} has no result to reset.");
        }
        LastResetReason = Guard.Required(reason, "Reason", 500) + $" ({actor})";
        ResetCount = ResetCount + 1;
        InspectedCount = 0;
        DefectiveCount = 0;
        MeanValue = null;
        MinimumValue = null;
        MaximumValue = null;
        Verdict = null;
        DefectCodeId = null;
        Comment = null;
        RecordedBy = null;
        RecordedAtUtc = null;
    }

    private void EnsureNotRecorded()
    {
        if (Verdict is not null)
        {
            throw new DomainException($"{Name} already has a result. Reset it with a reason to record it again.");
        }
    }

    private void Complete(Guid? defectCodeId, string? comment, DateTimeOffset now, string actor)
    {
        Verdict = DefectiveCount <= AcceptanceNumber ? InspectionVerdict.Pass : InspectionVerdict.Fail;
        if (DefectiveCount > 0)
        {
            DefectCodeId = defectCodeId;
        }
        else
        {
            DefectCodeId = null;
        }
        Comment = Guard.Optional(comment, "Comment", 1000);
        RecordedBy = actor;
        RecordedAtUtc = now;
    }
}
