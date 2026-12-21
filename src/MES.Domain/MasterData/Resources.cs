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

/// <summary>Settings of tool management: life, torque range, calibration and where the tool is mounted.</summary>
public sealed record ToolManagementData(
    decimal? LifeLimit,
    string? LifeUnit,
    int LifeWarningPercent,
    bool IsTorqueTool,
    decimal? TorqueMinimumNewtonMetres,
    decimal? TorqueMaximumNewtonMetres,
    int? CalibrationIntervalDays);

/// <summary>
/// Tool master with tool management (Phase 7b): tool life (uses until regrind or replacement), usage counters,
/// torque tool range, calibration interval and due date, and the machine or work center the tool is mounted on.
/// A tool can only be used when <see cref="UsageProblems"/> finds nothing: not retired, not in maintenance or
/// calibration, calibration not overdue or failed, and life not used up.
/// </summary>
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
        LifeWarningPercent = 90;
        Update(name, toolType, serialNumber, plantId, calibrationDueOn);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? ToolType { get; private set; }
    public string? SerialNumber { get; private set; }
    public Guid? PlantId { get; private set; }
    public DateOnly? CalibrationDueOn { get; private set; }
    public ToolStatus Status { get; private set; }

    /// <summary>Uses (or cycles, strokes, shots) allowed before the tool must be reground or replaced. Null: no limit.</summary>
    public decimal? LifeLimit { get; private set; }
    public string? LifeUnit { get; private set; }
    /// <summary>A warning is shown when this share of the life is used.</summary>
    public int LifeWarningPercent { get; private set; }
    /// <summary>Usage since the last regrind or replacement.</summary>
    public decimal UsageCount { get; private set; }
    /// <summary>Usage over the whole life of the tool, never reset.</summary>
    public decimal TotalUsageCount { get; private set; }
    public int RegrindCount { get; private set; }
    public DateTimeOffset? LastUsedAtUtc { get; private set; }

    public bool IsTorqueTool { get; private set; }
    public decimal? TorqueMinimumNewtonMetres { get; private set; }
    public decimal? TorqueMaximumNewtonMetres { get; private set; }

    /// <summary>Days between calibrations; null when the tool needs no calibration.</summary>
    public int? CalibrationIntervalDays { get; private set; }
    public DateOnly? LastCalibratedOn { get; private set; }
    public bool LastCalibrationFailed { get; private set; }

    /// <summary>Machine the tool is mounted on (its usage is counted when that machine reports production).</summary>
    public Guid? AssignedMachineId { get; private set; }
    public Guid? AssignedWorkCenterId { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }

    public bool RequiresCalibration => CalibrationIntervalDays is not null || CalibrationDueOn is not null;

    public decimal? LifeRemaining => LifeLimit is { } lifeLimit ? lifeLimit - UsageCount : null;

    public decimal? LifeUsedPercent => LifeLimit is { } lifeLimit && lifeLimit > 0
        ? Math.Round(UsageCount * 100m / lifeLimit, 1)
        : null;

    public bool IsLifeWarning => LifeUsedPercent is { } usedPercent && usedPercent >= LifeWarningPercent;

    public bool IsLifeExhausted => LifeLimit is { } lifeLimit && UsageCount >= lifeLimit;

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
        if (status == ToolStatus.Retired)
        {
            AssignedMachineId = null;
            AssignedWorkCenterId = null;
            AssignedAtUtc = null;
        }
    }

    public void ConfigureManagement(ToolManagementData managementData)
    {
        if (managementData.LifeLimit is { } lifeLimit && lifeLimit <= 0)
        {
            throw new DomainException("The tool life limit must be greater than zero.");
        }
        if (managementData.LifeWarningPercent is < 1 or > 100)
        {
            throw new DomainException("The life warning must be between 1 and 100 percent.");
        }
        if (managementData.CalibrationIntervalDays is { } intervalDays && intervalDays <= 0)
        {
            throw new DomainException("The calibration interval must be at least one day.");
        }
        if (managementData.IsTorqueTool)
        {
            var minimum = managementData.TorqueMinimumNewtonMetres;
            var maximum = managementData.TorqueMaximumNewtonMetres;
            if (minimum is null || maximum is null || minimum < 0 || minimum >= maximum)
            {
                throw new DomainException("A torque tool needs a torque range with a minimum below the maximum.");
            }
        }
        LifeLimit = managementData.LifeLimit;
        LifeUnit = managementData.LifeLimit is null ? null : Guard.Optional(managementData.LifeUnit, "Life unit", 30) ?? "uses";
        LifeWarningPercent = managementData.LifeWarningPercent;
        IsTorqueTool = managementData.IsTorqueTool;
        TorqueMinimumNewtonMetres = managementData.IsTorqueTool ? managementData.TorqueMinimumNewtonMetres : null;
        TorqueMaximumNewtonMetres = managementData.IsTorqueTool ? managementData.TorqueMaximumNewtonMetres : null;
        CalibrationIntervalDays = managementData.CalibrationIntervalDays;
        if (CalibrationIntervalDays is { } days && CalibrationDueOn is null && LastCalibratedOn is { } lastCalibratedOn)
        {
            CalibrationDueOn = lastCalibratedOn.AddDays(days);
        }
    }

    /// <summary>Mounts the tool on a machine and/or work center (both null: back in the tool crib).</summary>
    public void Assign(Guid? machineId, Guid? workCenterId, DateTimeOffset now)
    {
        if (Status == ToolStatus.Retired)
        {
            throw new DomainException($"Tool {Code} is retired and cannot be assigned.");
        }
        AssignedMachineId = machineId;
        AssignedWorkCenterId = workCenterId;
        AssignedAtUtc = machineId is null && workCenterId is null ? null : now;
    }

    /// <summary>Counts usage. Returns true when this use crossed the life warning or the life limit.</summary>
    public bool RecordUsage(decimal quantity, DateTimeOffset now)
    {
        Guard.Positive(quantity, "Usage");
        var wasWarning = IsLifeWarning;
        var wasExhausted = IsLifeExhausted;
        UsageCount += quantity;
        TotalUsageCount += quantity;
        LastUsedAtUtc = now;
        return (!wasWarning && IsLifeWarning) || (!wasExhausted && IsLifeExhausted);
    }

    /// <summary>The tool was reground or its cutting edge replaced: the life counts again from zero.</summary>
    public void ResetLife(bool isRegrind)
    {
        if (Status == ToolStatus.Retired)
        {
            throw new DomainException($"Tool {Code} is retired.");
        }
        UsageCount = 0;
        if (isRegrind)
        {
            RegrindCount++;
        }
    }

    /// <summary>Takes over a calibration of this tool. A failed calibration blocks the tool until it passes.</summary>
    public void ApplyCalibration(DateOnly calibratedOn, bool failed, DateOnly? nextDueOn)
    {
        if (LastCalibratedOn is { } lastCalibratedOn && calibratedOn < lastCalibratedOn)
        {
            throw new DomainException($"Tool {Code} already has a newer calibration ({lastCalibratedOn:yyyy-MM-dd}).");
        }
        LastCalibratedOn = calibratedOn;
        LastCalibrationFailed = failed;
        CalibrationDueOn = failed ? null : nextDueOn ?? CalibrationDueOn;
        if (Status == ToolStatus.InCalibration && !failed)
        {
            Status = ToolStatus.Available;
        }
    }

    /// <summary>Reasons the tool cannot be used now; empty when it can.</summary>
    public IReadOnlyList<string> UsageProblems(DateOnly today)
    {
        var problems = new List<string>();
        switch (Status)
        {
            case ToolStatus.Retired:
                problems.Add($"Tool {Code} is retired.");
                break;
            case ToolStatus.InMaintenance:
                problems.Add($"Tool {Code} is in maintenance.");
                break;
            case ToolStatus.InCalibration:
                problems.Add($"Tool {Code} is in calibration.");
                break;
        }
        if (LastCalibrationFailed)
        {
            problems.Add($"Tool {Code} failed its last calibration.");
        }
        else if (IsCalibrationOverdue(today))
        {
            problems.Add($"Tool {Code} calibration was due on {CalibrationDueOn:yyyy-MM-dd}.");
        }
        else if (CalibrationIntervalDays is not null && CalibrationDueOn is null)
        {
            problems.Add($"Tool {Code} needs calibration but has never been calibrated.");
        }
        if (IsLifeExhausted)
        {
            problems.Add($"Tool {Code} reached its life limit ({UsageCount:0.##} of {LifeLimit:0.##} {LifeUnit}).");
        }
        return problems;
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
