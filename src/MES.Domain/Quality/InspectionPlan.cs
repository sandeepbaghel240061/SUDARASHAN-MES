using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>The data of an inspection characteristic, as entered by a quality planner.</summary>
public sealed record InspectionCharacteristicData(
    int? Sequence,
    string Name,
    CharacteristicType Type,
    decimal? NominalValue,
    decimal? LowerLimit,
    decimal? UpperLimit,
    Guid? UomId,
    Guid? SamplingPlanId,
    DefectSeverity Severity,
    bool IsMandatory,
    bool IsSpcRelevant,
    string? InspectionMethod,
    string? Instructions);

/// <summary>
/// A quality plan (inspection plan) for one material: which characteristics are checked in an incoming, in-process
/// or final inspection, with their limits, sampling and defect class. Plans are versioned: a released version
/// cannot be changed; a new draft version replaces it when it is released. A plan is released by a different person
/// than the one who last changed it (segregation of duties).
/// </summary>
public class InspectionPlan : TenantEntity
{
    private readonly List<InspectionCharacteristic> _characteristics = [];

    private InspectionPlan() { }

    public InspectionPlan(
        string code,
        int planVersion,
        string name,
        InspectionType inspectionType,
        Guid materialId,
        Guid? supplierId,
        Guid? plantId,
        string? description,
        string actor)
    {
        Code = Guard.Code(code, "Plan code");
        if (planVersion < 1)
        {
            throw new DomainException("The plan version starts at 1.");
        }
        if (materialId == Guid.Empty)
        {
            throw new DomainException("An inspection plan needs a material.");
        }
        if (supplierId is not null && inspectionType != InspectionType.Incoming)
        {
            throw new DomainException("Only an incoming inspection plan can be limited to one supplier.");
        }
        PlanVersion = planVersion;
        InspectionType = inspectionType;
        MaterialId = materialId;
        SupplierId = supplierId;
        PlantId = plantId;
        Status = InspectionPlanStatus.Draft;
        UpdateHeader(name, description, actor);
    }

    public string Code { get; private set; } = default!;
    /// <summary>Version number of the plan (1, 2, 3 ...). The row version for concurrency is <c>Version</c>.</summary>
    public int PlanVersion { get; private set; }
    public string Name { get; private set; } = default!;
    public InspectionType InspectionType { get; private set; }
    public Guid MaterialId { get; private set; }
    /// <summary>Incoming plans only: the plan applies to deliveries of this supplier (null = every supplier).</summary>
    public Guid? SupplierId { get; private set; }
    /// <summary>The plan applies to this plant only (null = every plant).</summary>
    public Guid? PlantId { get; private set; }
    public string? Description { get; private set; }
    public InspectionPlanStatus Status { get; private set; }
    /// <summary>Who last changed the content of the draft. That person cannot release it.</summary>
    public string LastEditedBy { get; private set; } = default!;
    public string? ReleasedBy { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }
    public IReadOnlyCollection<InspectionCharacteristic> Characteristics => _characteristics;

    public void UpdateHeader(string name, string? description, string actor)
    {
        EnsureDraft();
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description", 2000);
        LastEditedBy = actor;
    }

    public InspectionCharacteristic AddCharacteristic(InspectionCharacteristicData data, string actor)
    {
        EnsureDraft();
        var sequence = data.Sequence
            ?? (_characteristics.Count == 0 ? 10 : _characteristics.Max(characteristic => characteristic.Sequence) + 10);
        if (_characteristics.Any(characteristic => characteristic.Sequence == sequence))
        {
            throw new DomainException($"Characteristic {sequence} already exists in the plan.");
        }
        var characteristic = new InspectionCharacteristic(Id, sequence, data);
        _characteristics.Add(characteristic);
        LastEditedBy = actor;
        return characteristic;
    }

    public void UpdateCharacteristic(Guid characteristicId, InspectionCharacteristicData data, string actor)
    {
        EnsureDraft();
        var characteristic = GetCharacteristic(characteristicId);
        if (data.Sequence is { } newSequence
            && newSequence != characteristic.Sequence
            && _characteristics.Any(otherCharacteristic => otherCharacteristic.Sequence == newSequence))
        {
            throw new DomainException($"Characteristic {newSequence} already exists in the plan.");
        }
        characteristic.Apply(data.Sequence ?? characteristic.Sequence, data);
        LastEditedBy = actor;
    }

    public void RemoveCharacteristic(Guid characteristicId, string actor)
    {
        EnsureDraft();
        _characteristics.Remove(GetCharacteristic(characteristicId));
        LastEditedBy = actor;
    }

    public InspectionCharacteristic GetCharacteristic(Guid characteristicId)
    {
        var characteristic = _characteristics.FirstOrDefault(existing => existing.Id == characteristicId);
        if (characteristic is null)
        {
            throw new DomainException("Characteristic not found in this plan.");
        }
        return characteristic;
    }

    /// <summary>
    /// Releases the draft. The caller marks the previously released version of the same plan code obsolete
    /// (see <see cref="MakeObsolete"/>).
    /// </summary>
    public void Release(DateTimeOffset now, string actor)
    {
        EnsureDraft();
        if (_characteristics.Count == 0)
        {
            throw new DomainException($"Plan {Code} has no characteristics to inspect.");
        }
        if (string.Equals(actor, LastEditedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"Plan {Code} was last changed by {LastEditedBy}; another person must release it (segregation of duties).");
        }
        Status = InspectionPlanStatus.Released;
        ReleasedBy = actor;
        ReleasedAtUtc = now;
    }

    public void MakeObsolete()
    {
        if (Status == InspectionPlanStatus.Obsolete)
        {
            throw new DomainException($"Plan {Code} version {PlanVersion} is already obsolete.");
        }
        Status = InspectionPlanStatus.Obsolete;
    }

    /// <summary>A new draft version with the same header and characteristics.</summary>
    public InspectionPlan NewVersion(int nextVersion, string actor)
    {
        if (Status == InspectionPlanStatus.Draft)
        {
            throw new DomainException($"Plan {Code} version {PlanVersion} is still a draft; change it instead.");
        }
        if (nextVersion <= PlanVersion)
        {
            throw new DomainException("The new version must be higher than the current one.");
        }
        var copy = new InspectionPlan(
            Code,
            nextVersion,
            Name,
            InspectionType,
            MaterialId,
            SupplierId,
            PlantId,
            Description,
            actor);
        foreach (var characteristic in _characteristics.OrderBy(existing => existing.Sequence))
        {
            copy.AddCharacteristic(characteristic.ToData(), actor);
        }
        return copy;
    }

    private void EnsureDraft()
    {
        if (Status != InspectionPlanStatus.Draft)
        {
            throw new DomainException(
                $"Plan {Code} version {PlanVersion} is {Status} and cannot be changed. Create a new version.");
        }
    }
}

/// <summary>
/// One characteristic of an inspection plan: what is checked (a measured value with specification limits, or a
/// pass / fail attribute), how many units are sampled and how serious a failure is.
/// </summary>
public class InspectionCharacteristic : Entity
{
    private InspectionCharacteristic() { }

    internal InspectionCharacteristic(Guid inspectionPlanId, int sequence, InspectionCharacteristicData data)
    {
        InspectionPlanId = inspectionPlanId;
        Apply(sequence, data);
    }

    public Guid InspectionPlanId { get; private set; }
    public int Sequence { get; private set; }
    public string Name { get; private set; } = default!;
    public CharacteristicType Type { get; private set; }
    public decimal? NominalValue { get; private set; }
    /// <summary>Lower specification limit (LSL).</summary>
    public decimal? LowerLimit { get; private set; }
    /// <summary>Upper specification limit (USL).</summary>
    public decimal? UpperLimit { get; private set; }
    public Guid? UomId { get; private set; }
    /// <summary>Sampling plan; without one a single sample with no defects allowed is inspected.</summary>
    public Guid? SamplingPlanId { get; private set; }
    /// <summary>Defect class of a failure. Critical characteristics accept no defective unit.</summary>
    public DefectSeverity Severity { get; private set; }
    /// <summary>The usage decision needs a result for this characteristic.</summary>
    public bool IsMandatory { get; private set; }
    /// <summary>Measured values are charted in statistical process control.</summary>
    public bool IsSpcRelevant { get; private set; }
    /// <summary>Gauge or method, for example "Caliper 0-150 mm" or "Visual under 500 lx".</summary>
    public string? InspectionMethod { get; private set; }
    public string? Instructions { get; private set; }

    internal void Apply(int sequence, InspectionCharacteristicData data)
    {
        if (sequence <= 0)
        {
            throw new DomainException("Sequence must be greater than zero.");
        }
        SpecificationLimits.Validate(data.Type, data.NominalValue, data.LowerLimit, data.UpperLimit);
        Sequence = sequence;
        Name = Guard.Required(data.Name, "Characteristic");
        Type = data.Type;
        NominalValue = data.Type == CharacteristicType.Variable ? data.NominalValue : null;
        LowerLimit = data.Type == CharacteristicType.Variable ? data.LowerLimit : null;
        UpperLimit = data.Type == CharacteristicType.Variable ? data.UpperLimit : null;
        UomId = data.UomId;
        SamplingPlanId = data.SamplingPlanId;
        Severity = data.Severity;
        IsMandatory = data.IsMandatory;
        IsSpcRelevant = data.Type == CharacteristicType.Variable && data.IsSpcRelevant;
        InspectionMethod = Guard.Optional(data.InspectionMethod, "Inspection method", 200);
        Instructions = Guard.Optional(data.Instructions, "Instructions", 2000);
    }

    public InspectionCharacteristicData ToData()
    {
        return new InspectionCharacteristicData(
            Sequence,
            Name,
            Type,
            NominalValue,
            LowerLimit,
            UpperLimit,
            UomId,
            SamplingPlanId,
            Severity,
            IsMandatory,
            IsSpcRelevant,
            InspectionMethod,
            Instructions);
    }
}

/// <summary>Shared checks of specification limits.</summary>
public static class SpecificationLimits
{
    public static void Validate(CharacteristicType type, decimal? nominalValue, decimal? lowerLimit, decimal? upperLimit)
    {
        if (type != CharacteristicType.Variable)
        {
            return;
        }
        if (lowerLimit is null && upperLimit is null)
        {
            throw new DomainException("A measured characteristic needs a lower or an upper specification limit.");
        }
        if (lowerLimit is { } lower && upperLimit is { } upper && upper < lower)
        {
            throw new DomainException("The upper specification limit must not be below the lower one.");
        }
        if (nominalValue is { } nominal)
        {
            var belowLower = lowerLimit is { } lowerValue && nominal < lowerValue;
            var aboveUpper = upperLimit is { } upperValue && nominal > upperValue;
            if (belowLower || aboveUpper)
            {
                throw new DomainException("The nominal value must lie within the specification limits.");
            }
        }
    }

    public static bool IsWithin(decimal value, decimal? lowerLimit, decimal? upperLimit)
    {
        if (lowerLimit is { } lower && value < lower)
        {
            return false;
        }
        if (upperLimit is { } upper && value > upper)
        {
            return false;
        }
        return true;
    }
}
