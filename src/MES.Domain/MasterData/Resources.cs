using MES.Domain.Common;

namespace MES.Domain.MasterData;

/// <summary>Operator (person) master. May be linked to a login account.</summary>
public class Operator : TenantEntity
{
    private Operator() { }

    public Operator(
        string employeeNumber,
        string firstName,
        string lastName,
        Guid? plantId,
        string? badgeId,
        Guid? userId)
    {
        EmployeeNumber = Guard.Code(employeeNumber, "Employee number");
        Update(firstName, lastName, plantId, badgeId, userId);
    }

    public string EmployeeNumber { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public Guid? PlantId { get; private set; }
    public string? BadgeId { get; private set; }
    public Guid? UserId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public string FullName => $"{FirstName} {LastName}";

    public void Update(string firstName, string lastName, Guid? plantId, string? badgeId, Guid? userId)
    {
        FirstName = Guard.Required(firstName, "First name", 100);
        LastName = Guard.Required(lastName, "Last name", 100);
        PlantId = plantId;
        BadgeId = Guard.Optional(badgeId, "Badge id", 50);
        UserId = userId;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}

public enum ToolStatus
{
    Available = 1,
    InUse = 2,
    InCalibration = 3,
    InMaintenance = 4,
    Retired = 5,
}

/// <summary>Basic tool master. Tool life, usage and calibration workflows arrive in Phase 7.</summary>
public class Tool : TenantEntity
{
    private Tool() { }

    public Tool(
        string code,
        string name,
        string? toolType,
        string? serialNumber,
        Guid? plantId,
        DateOnly? calibrationDueOn)
    {
        Code = Guard.Code(code, "Tool code");
        Status = ToolStatus.Available;
        Update(name, toolType, serialNumber, plantId, calibrationDueOn);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? ToolType { get; private set; }
    public string? SerialNumber { get; private set; }
    public Guid? PlantId { get; private set; }
    public DateOnly? CalibrationDueOn { get; private set; }
    public ToolStatus Status { get; private set; }

    public bool IsCalibrationOverdue(DateOnly today) => CalibrationDueOn is not null && CalibrationDueOn < today;

    public void Update(string name, string? toolType, string? serialNumber, Guid? plantId, DateOnly? calibrationDueOn)
    {
        Name = Guard.Required(name, "Name");
        ToolType = Guard.Optional(toolType, "Tool type", 100);
        SerialNumber = Guard.Optional(serialNumber, "Serial number", 100);
        PlantId = plantId;
        CalibrationDueOn = calibrationDueOn;
    }

    public void ChangeStatus(ToolStatus status)
    {
        if (Status == ToolStatus.Retired)
        {
            throw new DomainException($"Tool {Code} is retired.");
        }
        Status = status;
    }
}

public enum OperationType
{
    Assembly = 1,
    Machining = 2,
    Processing = 3,
    Inspection = 4,
    Test = 5,
    Packaging = 6,
    Transport = 7,
    Rework = 8,
}

/// <summary>Operation master: a reusable operation definition that routings (Phase 2) will reference.</summary>
public class OperationDefinition : TenantEntity
{
    private OperationDefinition() { }

    public OperationDefinition(
        string code,
        string name,
        string? description,
        OperationType type,
        decimal setupTimeSeconds,
        decimal cycleTimeSeconds,
        Guid? defaultWorkCenterId,
        bool requiresQualityCheck)
    {
        Code = Guard.Code(code, "Operation code");
        Update(name, description, type, setupTimeSeconds, cycleTimeSeconds, defaultWorkCenterId, requiresQualityCheck);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public OperationType Type { get; private set; }
    public decimal SetupTimeSeconds { get; private set; }
    public decimal CycleTimeSeconds { get; private set; }
    public Guid? DefaultWorkCenterId { get; private set; }
    public bool RequiresQualityCheck { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(
        string name,
        string? description,
        OperationType type,
        decimal setupTimeSeconds,
        decimal cycleTimeSeconds,
        Guid? defaultWorkCenterId,
        bool requiresQualityCheck)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Type = type;
        SetupTimeSeconds = Guard.NonNegative(setupTimeSeconds, "Setup time");
        CycleTimeSeconds = Guard.Positive(cycleTimeSeconds, "Cycle time");
        DefaultWorkCenterId = defaultWorkCenterId;
        RequiresQualityCheck = requiresQualityCheck;
    }

    /// <summary>Standard time to produce a quantity: setup + quantity x cycle.</summary>
    public decimal StandardTimeSeconds(decimal quantity)
    {
        return SetupTimeSeconds + Guard.NonNegative(quantity, "Quantity") * CycleTimeSeconds;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
