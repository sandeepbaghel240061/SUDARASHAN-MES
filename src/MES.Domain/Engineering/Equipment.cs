using MES.Domain.Common;
using MES.Domain.Maintenance;

namespace MES.Domain.Engineering;

public enum EquipmentClass
{
    Machine = 1,
    Robot = 2,
    Fixture = 3,
    Jig = 4,
    Mold = 5,
    Die = 6,
    Gauge = 7,
    Vessel = 8,
    Conveyor = 9,
    TestStation = 10,
    Oven = 11,
    Other = 12,
}

public enum EquipmentStatus
{
    Available = 1,
    InUse = 2,
    Down = 3,
    UnderMaintenance = 4,
    Retired = 5,
}

/// <summary>
/// Equipment master: physical assets used by operations, organised in a parent/child asset hierarchy
/// (e.g. a press line → press → die). An equipment record can be linked to a machine of the organization
/// hierarchy. Maintenance plans, work orders and calibration records (Phase 7b) refer to it; a breakdown sets it
/// Down, maintenance work sets it UnderMaintenance, and a failed or overdue calibration blocks its use.
/// </summary>
public class Equipment : TenantEntity
{
    private readonly List<EquipmentProperty> _properties = [];

    private Equipment() { }

    public Equipment(string code, string name, EquipmentClass equipmentClass, Guid plantId)
    {
        Code = Guard.Code(code, "Equipment code");
        PlantId = plantId;
        Status = EquipmentStatus.Available;
        Name = Guard.Required(name, "Name");
        Class = equipmentClass;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public EquipmentClass Class { get; private set; }
    public Guid PlantId { get; private set; }
    public Guid? ParentEquipmentId { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    /// <summary>Link to the machine in the organization hierarchy, if this asset is a machine.</summary>
    public Guid? MachineId { get; private set; }
    public string? Manufacturer { get; private set; }
    public string? Model { get; private set; }
    public string? SerialNumber { get; private set; }
    public string? AssetNumber { get; private set; }
    public DateOnly? CommissionedOn { get; private set; }
    public EquipmentStatus Status { get; private set; }
    /// <summary>Set when the asset is retired (end of its life cycle).</summary>
    public DateOnly? DecommissionedOn { get; private set; }

    /// <summary>Days between calibrations; null when the asset does not need calibration.</summary>
    public int? CalibrationIntervalDays { get; private set; }
    public DateOnly? LastCalibratedOn { get; private set; }
    public CalibrationResult? LastCalibrationResult { get; private set; }
    public DateOnly? CalibrationDueOn { get; private set; }

    public bool RequiresCalibration => CalibrationIntervalDays is not null;

    public IReadOnlyCollection<EquipmentProperty> Properties => _properties;

    /// <summary>True when calibration is required and it is overdue or the last calibration failed.</summary>
    public bool IsCalibrationBlocking(DateOnly today)
    {
        if (!RequiresCalibration)
        {
            return false;
        }
        if (LastCalibrationResult == CalibrationResult.Fail)
        {
            return true;
        }
        return CalibrationDueOn is null || CalibrationDueOn < today;
    }

    /// <summary>Sets the calibration interval (null: the asset needs no calibration).</summary>
    public void SetCalibrationInterval(int? intervalDays, DateOnly? firstDueOn)
    {
        if (intervalDays is { } days && days <= 0)
        {
            throw new DomainException("The calibration interval must be at least one day.");
        }
        CalibrationIntervalDays = intervalDays;
        if (intervalDays is null)
        {
            CalibrationDueOn = null;
        }
        else if (firstDueOn is not null)
        {
            CalibrationDueOn = firstDueOn;
        }
        else if (LastCalibratedOn is { } lastCalibratedOn)
        {
            CalibrationDueOn = lastCalibratedOn.AddDays(intervalDays.Value);
        }
    }

    /// <summary>Takes over the result of a calibration record of this asset.</summary>
    public void ApplyCalibration(CalibrationRecord calibrationRecord)
    {
        if (calibrationRecord.EquipmentId != Id)
        {
            throw new DomainException("The calibration record belongs to another asset.");
        }
        if (LastCalibratedOn is { } lastCalibratedOn && calibrationRecord.CalibratedOn < lastCalibratedOn)
        {
            throw new DomainException($"Equipment {Code} already has a newer calibration ({lastCalibratedOn:yyyy-MM-dd}).");
        }
        LastCalibratedOn = calibrationRecord.CalibratedOn;
        LastCalibrationResult = calibrationRecord.Result;
        CalibrationDueOn = calibrationRecord.NextDueOn;
    }

    /// <summary>Ends the asset's life cycle. A retired asset cannot be changed back.</summary>
    public void Retire(DateOnly decommissionedOn)
    {
        ChangeStatus(EquipmentStatus.Retired);
        DecommissionedOn = decommissionedOn;
    }

    public void Update(
        string name,
        string? description,
        EquipmentClass equipmentClass,
        Guid? workCenterId,
        Guid? machineId,
        string? manufacturer,
        string? model,
        string? serialNumber,
        string? assetNumber,
        DateOnly? commissionedOn)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Class = equipmentClass;
        WorkCenterId = workCenterId;
        MachineId = machineId;
        Manufacturer = Guard.Optional(manufacturer, "Manufacturer", 100);
        Model = Guard.Optional(model, "Model", 100);
        SerialNumber = Guard.Optional(serialNumber, "Serial number", 100);
        AssetNumber = Guard.Optional(assetNumber, "Asset number", 50);
        CommissionedOn = commissionedOn;
    }

    /// <summary>Moves the asset under a parent. The caller supplies the parent's ancestor chain to prevent loops.</summary>
    public void SetParent(Guid? parentId, IReadOnlyCollection<Guid> parentAncestors)
    {
        if (parentId == Id || (parentId is not null && parentAncestors.Contains(Id)))
        {
            throw new DomainException("An equipment item cannot be placed under itself or one of its own children.");
        }
        ParentEquipmentId = parentId;
    }

    public void ChangeStatus(EquipmentStatus status)
    {
        if (Status == EquipmentStatus.Retired)
        {
            throw new DomainException($"Equipment {Code} is retired.");
        }
        Status = status;
    }

    public void SetProperty(string name, string value, string? unit)
    {
        var key = Guard.Required(name, "Property name", 100);
        var existing = _properties.FirstOrDefault(equipmentProperty => string.Equals(
            equipmentProperty.Name,
            key,
            StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            existing.Set(value, unit);
        }
        else
        {
            _properties.Add(new EquipmentProperty(Id, key, value, unit));
        }
    }

    public void RemoveProperty(string name)
    {
        var equipmentProperty = _properties.FirstOrDefault(existingEquipmentProperty => string.Equals(
            existingEquipmentProperty.Name,
            name,
            StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"Property '{name}' not found.");
        _properties.Remove(equipmentProperty);
    }
}

/// <summary>Technical attribute of an equipment item, e.g. "Tonnage = 400 t".</summary>
public class EquipmentProperty : Entity
{
    private EquipmentProperty() { }

    internal EquipmentProperty(Guid equipmentId, string name, string value, string? unit)
    {
        EquipmentId = equipmentId;
        Name = name;
        Set(value, unit);
    }

    public Guid EquipmentId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Value { get; private set; } = default!;
    public string? Unit { get; private set; }

    internal void Set(string value, string? unit)
    {
        Value = Guard.Required(value, "Property value", 500);
        Unit = Guard.Optional(unit, "Unit", 20);
    }
}

public enum ResourceType
{
    Machine = 1,
    Labor = 2,
    Tool = 3,
    Equipment = 4,
    WorkCenter = 5,
    Other = 6,
}

/// <summary>
/// Resource master: a capacity that operations consume (a machine group, a labour pool, a test bay …). Routings
/// assign resources to operations; scheduling (Phase 4) plans against the available capacity.
/// </summary>
public class ManufacturingResource : TenantEntity
{
    private ManufacturingResource() { }

    public ManufacturingResource(string code, string name, ResourceType type, Guid plantId)
    {
        Code = Guard.Code(code, "Resource code");
        PlantId = plantId;
        Name = Guard.Required(name, "Name");
        Type = type;
        Units = 1;
        EfficiencyPercent = 100;
        HoursPerDay = 8;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public ResourceType Type { get; private set; }
    public Guid PlantId { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    public Guid? EquipmentId { get; private set; }
    /// <summary>Number of identical units (machines or people) in the resource.</summary>
    public int Units { get; private set; }
    public decimal HoursPerDay { get; private set; }
    public decimal EfficiencyPercent { get; private set; }
    public decimal? CostRatePerHour { get; private set; }
    public string? CurrencyCode { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Available productive hours per day: units × hours × efficiency.</summary>
    public decimal CapacityHoursPerDay => Units * HoursPerDay * EfficiencyPercent / 100m;

    public void Update(
        string name,
        string? description,
        ResourceType type,
        Guid? workCenterId,
        Guid? equipmentId,
        int units,
        decimal hoursPerDay,
        decimal efficiencyPercent,
        decimal? costRatePerHour,
        string? currencyCode)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Type = type;
        WorkCenterId = workCenterId;
        EquipmentId = equipmentId;
        Units = units is >= 1 and <= 10000 ? units : throw new DomainException("Units must be between 1 and 10000.");
        HoursPerDay = hoursPerDay is > 0 and <= 24
            ? hoursPerDay
            : throw new DomainException("Hours per day must be greater than 0 and at most 24.");
        EfficiencyPercent = efficiencyPercent is > 0 and <= 200
            ? efficiencyPercent
            : throw new DomainException("Efficiency must be greater than 0 and at most 200 percent.");
        CostRatePerHour = costRatePerHour is null ? null : Guard.NonNegative(costRatePerHour.Value, "Cost rate");
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? null : Guard.CurrencyCode(currencyCode);
        if (CostRatePerHour is not null && CurrencyCode is null)
        {
            throw new DomainException("Enter the currency of the cost rate.");
        }
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
