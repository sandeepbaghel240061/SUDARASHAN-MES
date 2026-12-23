using MES.Domain.Common;

namespace MES.Domain.Maintenance;

/// <summary>What a maintenance plan or work order is for: exactly one equipment item or one tool.</summary>
public sealed record MaintenanceTarget(Guid? EquipmentId, Guid? ToolId)
{
    public static MaintenanceTarget ForEquipment(Guid equipmentId)
    {
        return new MaintenanceTarget(equipmentId, null);
    }

    public static MaintenanceTarget ForTool(Guid toolId)
    {
        return new MaintenanceTarget(null, toolId);
    }

    /// <summary>Throws unless exactly one of equipment and tool is given.</summary>
    public void EnsureValid()
    {
        var hasEquipment = EquipmentId is not null;
        var hasTool = ToolId is not null;
        if (hasEquipment == hasTool)
        {
            throw new DomainException("Choose either an equipment item or a tool, not both and not neither.");
        }
    }
}

/// <summary>Values of a maintenance plan header.</summary>
public sealed record MaintenancePlanData(
    string Name,
    string? Description,
    MaintenanceType Type,
    MaintenanceTrigger Trigger,
    int? IntervalDays,
    decimal? UsageInterval,
    string? UsageUnit,
    int LeadDays,
    MaintenancePriority Priority,
    int EstimatedMinutes);

/// <summary>
/// A preventive, predictive, inspection or calibration plan for one equipment item or one tool: when it is due
/// (every N days, every N units of usage, or whichever comes first), the task checklist and the spare parts that
/// a generated work order starts with. The maintenance housekeeping creates a work order when the plan becomes due
/// and no work order of the plan is still open. Completing that work order moves the plan to its next due date.
/// </summary>
public class MaintenancePlan : TenantEntity
{
    private readonly List<MaintenancePlanTask> _tasks = [];
    private readonly List<MaintenancePlanSparePart> _spareParts = [];

    private MaintenancePlan() { }

    public MaintenancePlan(string code, MaintenanceTarget target, Guid? plantId, MaintenancePlanData planData, DateOnly startsOn)
    {
        target.EnsureValid();
        Code = Guard.Code(code, "Plan code");
        EquipmentId = target.EquipmentId;
        ToolId = target.ToolId;
        PlantId = plantId;
        IsActive = true;
        Update(planData);
        NextDueOn = IntervalDays is { } intervalDays ? startsOn.AddDays(intervalDays) : null;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? EquipmentId { get; private set; }
    public Guid? ToolId { get; private set; }
    public Guid? PlantId { get; private set; }
    public MaintenanceType Type { get; private set; }
    public MaintenanceTrigger Trigger { get; private set; }
    /// <summary>Calendar interval in days (calendar triggers).</summary>
    public int? IntervalDays { get; private set; }
    /// <summary>Usage interval in <see cref="UsageUnit"/> (usage triggers).</summary>
    public decimal? UsageInterval { get; private set; }
    public string? UsageUnit { get; private set; }
    /// <summary>A work order is created this many days before the calendar due date.</summary>
    public int LeadDays { get; private set; }
    public MaintenancePriority Priority { get; private set; }
    public int EstimatedMinutes { get; private set; }
    public bool IsActive { get; private set; }

    public DateOnly? LastPerformedOn { get; private set; }
    /// <summary>Meter reading when the plan was last performed (usage triggers).</summary>
    public decimal MeterAtLastPerformance { get; private set; }
    /// <summary>Latest meter reading (operating hours, strokes, tool uses).</summary>
    public decimal CurrentMeterReading { get; private set; }
    public DateTimeOffset? MeterReadAtUtc { get; private set; }
    /// <summary>Next calendar due date (calendar triggers).</summary>
    public DateOnly? NextDueOn { get; private set; }

    public IReadOnlyCollection<MaintenancePlanTask> Tasks => _tasks;
    public IReadOnlyCollection<MaintenancePlanSparePart> SpareParts => _spareParts;

    public bool UsesCalendar => Trigger is MaintenanceTrigger.Calendar or MaintenanceTrigger.CalendarOrUsage;
    public bool UsesUsage => Trigger is MaintenanceTrigger.Usage or MaintenanceTrigger.CalendarOrUsage;

    /// <summary>Usage since the plan was last performed.</summary>
    public decimal UsageSinceLastPerformance => CurrentMeterReading - MeterAtLastPerformance;

    /// <summary>Usage left before the plan is due (negative when overdue). Null without a usage trigger.</summary>
    public decimal? UsageRemaining => UsesUsage && UsageInterval is { } usageInterval
        ? usageInterval - UsageSinceLastPerformance
        : null;

    public void Update(MaintenancePlanData planData)
    {
        if (planData.Type == MaintenanceType.Breakdown || planData.Type == MaintenanceType.Corrective)
        {
            throw new DomainException("A maintenance plan is for planned work: preventive, predictive, inspection or calibration.");
        }
        var usesCalendar = planData.Trigger is MaintenanceTrigger.Calendar or MaintenanceTrigger.CalendarOrUsage;
        var usesUsage = planData.Trigger is MaintenanceTrigger.Usage or MaintenanceTrigger.CalendarOrUsage;
        if (usesCalendar && (planData.IntervalDays is null || planData.IntervalDays <= 0))
        {
            throw new DomainException("A calendar plan needs an interval of at least one day.");
        }
        if (usesUsage && (planData.UsageInterval is null || planData.UsageInterval <= 0))
        {
            throw new DomainException("A usage plan needs a usage interval greater than zero.");
        }
        if (planData.LeadDays < 0)
        {
            throw new DomainException("Lead days cannot be negative.");
        }
        if (planData.EstimatedMinutes < 0)
        {
            throw new DomainException("Estimated minutes cannot be negative.");
        }
        var intervalChanged = IntervalDays != planData.IntervalDays;
        Name = Guard.Required(planData.Name, "Name");
        Description = Guard.Optional(planData.Description, "Description", 2000);
        Type = planData.Type;
        Trigger = planData.Trigger;
        IntervalDays = usesCalendar ? planData.IntervalDays : null;
        UsageInterval = usesUsage ? planData.UsageInterval : null;
        UsageUnit = usesUsage ? Guard.Optional(planData.UsageUnit, "Usage unit", 30) ?? "uses" : null;
        LeadDays = planData.LeadDays;
        Priority = planData.Priority;
        EstimatedMinutes = planData.EstimatedMinutes;
        if (!usesCalendar)
        {
            NextDueOn = null;
        }
        else if (intervalChanged && LastPerformedOn is { } lastPerformedOn && IntervalDays is { } newIntervalDays)
        {
            NextDueOn = lastPerformedOn.AddDays(newIntervalDays);
        }
    }

    /// <summary>Sets the calendar due date by hand (for example to align it with a planned shutdown).</summary>
    public void Reschedule(DateOnly nextDueOn)
    {
        if (!UsesCalendar)
        {
            throw new DomainException($"Plan {Code} has no calendar interval.");
        }
        NextDueOn = nextDueOn;
    }

    public void SetActive(bool active)
    {
        IsActive = active;
    }

    /// <summary>Replaces the checklist. Sequence numbers follow the order of the list.</summary>
    public void SetTasks(IReadOnlyList<MaintenanceTaskData> tasks)
    {
        _tasks.Clear();
        var sequence = 10;
        foreach (var task in tasks)
        {
            _tasks.Add(new MaintenancePlanTask(Id, sequence, task));
            sequence += 10;
        }
    }

    /// <summary>Replaces the planned spare parts.</summary>
    public void SetSpareParts(IReadOnlyList<(Guid MaterialId, decimal Quantity)> spareParts)
    {
        var duplicateMaterial = spareParts
            .GroupBy(sparePart => sparePart.MaterialId)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateMaterial is not null)
        {
            throw new DomainException("A spare part material is listed twice.");
        }
        _spareParts.Clear();
        foreach (var sparePart in spareParts)
        {
            _spareParts.Add(new MaintenancePlanSparePart(Id, sparePart.MaterialId, sparePart.Quantity));
        }
    }

    /// <summary>Records a new meter reading. Readings never go down, except when a meter is replaced (reset).</summary>
    public void RecordMeterReading(decimal reading, DateTimeOffset readAtUtc, bool meterWasReset = false)
    {
        Guard.NonNegative(reading, "Meter reading");
        if (meterWasReset)
        {
            // A new meter starts again from its own reading; usage already done since the last performance is kept.
            var usageSoFar = UsageSinceLastPerformance;
            CurrentMeterReading = reading;
            MeterAtLastPerformance = reading - usageSoFar;
        }
        else
        {
            if (reading < CurrentMeterReading)
            {
                throw new DomainException($"Meter reading {reading} is lower than the last reading {CurrentMeterReading}. Mark it as a meter reset if the meter was replaced.");
            }
            CurrentMeterReading = reading;
        }
        MeterReadAtUtc = readAtUtc;
    }

    /// <summary>True when the plan needs a work order on <paramref name="today"/>: the calendar due date minus the lead
    /// days is reached, or the usage since the last performance reached the usage interval.</summary>
    public bool IsDue(DateOnly today)
    {
        if (!IsActive)
        {
            return false;
        }
        if (UsesCalendar && NextDueOn is { } nextDueOn && today >= nextDueOn.AddDays(-LeadDays))
        {
            return true;
        }
        if (UsesUsage && UsageRemaining is { } usageRemaining && usageRemaining <= 0)
        {
            return true;
        }
        return false;
    }

    public bool IsOverdue(DateOnly today)
    {
        if (!IsActive)
        {
            return false;
        }
        if (UsesCalendar && NextDueOn is { } nextDueOn && today > nextDueOn)
        {
            return true;
        }
        return UsesUsage && UsageRemaining is { } usageRemaining && usageRemaining < 0;
    }

    /// <summary>Called when a work order of this plan is completed: the next due date counts from the day of the work,
    /// and the usage counts again from the current meter reading.</summary>
    public void RecordPerformed(DateOnly performedOn)
    {
        LastPerformedOn = performedOn;
        MeterAtLastPerformance = CurrentMeterReading;
        if (UsesCalendar && IntervalDays is { } intervalDays)
        {
            NextDueOn = performedOn.AddDays(intervalDays);
        }
    }
}

/// <summary>One step of a maintenance checklist.</summary>
public sealed record MaintenanceTaskData(string Description, bool RequiresMeasurement, string? Unit, decimal? LowerLimit, decimal? UpperLimit);

public class MaintenancePlanTask : Entity
{
    private MaintenancePlanTask() { }

    internal MaintenancePlanTask(Guid maintenancePlanId, int sequence, MaintenanceTaskData taskData)
    {
        MaintenancePlanId = maintenancePlanId;
        Sequence = sequence;
        Description = Guard.Required(taskData.Description, "Task description", 500);
        RequiresMeasurement = taskData.RequiresMeasurement;
        Unit = taskData.RequiresMeasurement ? Guard.Optional(taskData.Unit, "Unit", 30) : null;
        if (taskData.RequiresMeasurement && taskData.LowerLimit is { } lowerLimit && taskData.UpperLimit is { } upperLimit && lowerLimit > upperLimit)
        {
            throw new DomainException($"Task '{Description}': the lower limit is above the upper limit.");
        }
        LowerLimit = taskData.RequiresMeasurement ? taskData.LowerLimit : null;
        UpperLimit = taskData.RequiresMeasurement ? taskData.UpperLimit : null;
    }

    public Guid MaintenancePlanId { get; private set; }
    public int Sequence { get; private set; }
    public string Description { get; private set; } = default!;
    public bool RequiresMeasurement { get; private set; }
    public string? Unit { get; private set; }
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }

    public MaintenanceTaskData ToData()
    {
        return new MaintenanceTaskData(Description, RequiresMeasurement, Unit, LowerLimit, UpperLimit);
    }
}

public class MaintenancePlanSparePart : Entity
{
    private MaintenancePlanSparePart() { }

    internal MaintenancePlanSparePart(Guid maintenancePlanId, Guid materialId, decimal quantity)
    {
        MaintenancePlanId = maintenancePlanId;
        MaterialId = materialId;
        Quantity = Guard.Positive(quantity, "Spare part quantity");
    }

    public Guid MaintenancePlanId { get; private set; }
    public Guid MaterialId { get; private set; }
    public decimal Quantity { get; private set; }
}
