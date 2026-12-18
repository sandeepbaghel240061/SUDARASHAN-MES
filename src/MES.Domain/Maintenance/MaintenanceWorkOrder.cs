using MES.Domain.Common;

namespace MES.Domain.Maintenance;

/// <summary>Values that open a maintenance work order.</summary>
public sealed record MaintenanceWorkOrderData(
    MaintenanceType Type,
    MaintenancePriority Priority,
    string Title,
    string? Description,
    DateOnly? DueOn,
    Guid? MaintenancePlanId = null,
    Guid? AndonCallId = null,
    DateTimeOffset? FailureStartedAtUtc = null);

/// <summary>What the technician reports when the work is finished.</summary>
public sealed record MaintenanceCompletionData(
    string? FailureCode,
    string? Cause,
    string? Remedy,
    string? Notes,
    DateTimeOffset? RestoredAtUtc);

/// <summary>
/// A maintenance work order for one equipment item or one tool: preventive or predictive work generated from a plan,
/// a breakdown or corrective repair reported from the shop floor, an inspection or a calibration. It carries the
/// task checklist, the spare parts planned and used, the technicians' labor and, for breakdowns, the failure and
/// restore times that the MTBF and MTTR figures are calculated from.
/// <para>Open → Assigned → InProgress (⇄ OnHold) → Completed → Closed. Cancel is possible before completion.</para>
/// </summary>
public class MaintenanceWorkOrder : TenantEntity
{
    private readonly List<MaintenanceWorkOrderTask> _tasks = [];
    private readonly List<MaintenanceSparePartUse> _spareParts = [];
    private readonly List<MaintenanceLaborEntry> _laborEntries = [];

    private MaintenanceWorkOrder() { }

    public MaintenanceWorkOrder(
        string number,
        MaintenanceTarget target,
        Guid? plantId,
        MaintenanceWorkOrderData workOrderData,
        DateTimeOffset reportedAtUtc,
        string reportedBy)
    {
        target.EnsureValid();
        Number = Guard.Required(number, "Number", 30);
        EquipmentId = target.EquipmentId;
        ToolId = target.ToolId;
        PlantId = plantId;
        Type = workOrderData.Type;
        Priority = workOrderData.Priority;
        Title = Guard.Required(workOrderData.Title, "Title");
        Description = Guard.Optional(workOrderData.Description, "Description", 2000);
        DueOn = workOrderData.DueOn;
        MaintenancePlanId = workOrderData.MaintenancePlanId;
        AndonCallId = workOrderData.AndonCallId;
        ReportedAtUtc = reportedAtUtc;
        ReportedBy = Guard.Required(reportedBy, "Reported by", 256);
        Status = MaintenanceWorkOrderStatus.Open;
        if (Type == MaintenanceType.Breakdown)
        {
            var failureStartedAtUtc = workOrderData.FailureStartedAtUtc ?? reportedAtUtc;
            if (failureStartedAtUtc > reportedAtUtc)
            {
                throw new DomainException("The failure cannot start after it was reported.");
            }
            FailureStartedAtUtc = failureStartedAtUtc;
        }
    }

    public string Number { get; private set; } = default!;
    public Guid? EquipmentId { get; private set; }
    public Guid? ToolId { get; private set; }
    public Guid? PlantId { get; private set; }
    public MaintenanceType Type { get; private set; }
    public MaintenancePriority Priority { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateOnly? DueOn { get; private set; }
    public Guid? MaintenancePlanId { get; private set; }
    public Guid? AndonCallId { get; private set; }
    public MaintenanceWorkOrderStatus Status { get; private set; }

    public DateTimeOffset ReportedAtUtc { get; private set; }
    public string ReportedBy { get; private set; } = default!;
    /// <summary>User name of the technician who does the work.</summary>
    public string? AssignedTechnician { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }
    /// <summary>Breakdowns: when the asset stopped working.</summary>
    public DateTimeOffset? FailureStartedAtUtc { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public string? HoldReason { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    /// <summary>When the asset was back in service.</summary>
    public DateTimeOffset? RestoredAtUtc { get; private set; }
    public string? FailureCode { get; private set; }
    public string? Cause { get; private set; }
    public string? Remedy { get; private set; }
    public string? CompletionNotes { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? ClosedBy { get; private set; }
    public string? CancelReason { get; private set; }

    public IReadOnlyCollection<MaintenanceWorkOrderTask> Tasks => _tasks;
    public IReadOnlyCollection<MaintenanceSparePartUse> SpareParts => _spareParts;
    public IReadOnlyCollection<MaintenanceLaborEntry> LaborEntries => _laborEntries;

    public bool IsOpen => Status is not (MaintenanceWorkOrderStatus.Completed
        or MaintenanceWorkOrderStatus.Closed
        or MaintenanceWorkOrderStatus.Cancelled);

    public bool IsOverdue(DateOnly today)
    {
        return IsOpen && DueOn is { } dueOn && today > dueOn;
    }

    public int LaborMinutes => _laborEntries.Sum(laborEntry => laborEntry.Minutes);

    /// <summary>Minutes the asset was down (breakdowns: from failure to restore). Null until restored.</summary>
    public decimal? DowntimeMinutes
    {
        get
        {
            if (FailureStartedAtUtc is not { } failureStartedAtUtc || RestoredAtUtc is not { } restoredAtUtc)
            {
                return null;
            }
            return (decimal)(restoredAtUtc - failureStartedAtUtc).TotalMinutes;
        }
    }

    public void UpdateHeader(MaintenancePriority priority, string title, string? description, DateOnly? dueOn)
    {
        EnsureEditable();
        Priority = priority;
        Title = Guard.Required(title, "Title");
        Description = Guard.Optional(description, "Description", 2000);
        DueOn = dueOn;
    }

    /// <summary>Adds a checklist step (copied from a plan or added by hand while the order is open).</summary>
    public MaintenanceWorkOrderTask AddTask(MaintenanceTaskData taskData)
    {
        EnsureEditable();
        var nextSequence = _tasks.Count == 0 ? 10 : _tasks.Max(task => task.Sequence) + 10;
        var task = new MaintenanceWorkOrderTask(Id, nextSequence, taskData);
        _tasks.Add(task);
        return task;
    }

    public void RemoveTask(Guid taskId)
    {
        EnsureEditable();
        var task = GetTask(taskId);
        if (task.IsDone)
        {
            throw new DomainException("A task that is already done cannot be removed.");
        }
        _tasks.Remove(task);
    }

    /// <summary>Adds a planned spare part (copied from a plan or added by hand).</summary>
    public MaintenanceSparePartUse PlanSparePart(Guid materialId, decimal plannedQuantity)
    {
        EnsureEditable();
        if (_spareParts.Any(sparePart => sparePart.MaterialId == materialId))
        {
            throw new DomainException("This spare part is already on the work order.");
        }
        var sparePart = new MaintenanceSparePartUse(Id, materialId, Guard.NonNegative(plannedQuantity, "Planned quantity"));
        _spareParts.Add(sparePart);
        return sparePart;
    }

    public void Assign(string technician, DateTimeOffset now)
    {
        EnsureEditable();
        AssignedTechnician = Guard.Required(technician, "Technician", 256);
        AssignedAtUtc = now;
        if (Status == MaintenanceWorkOrderStatus.Open)
        {
            Status = MaintenanceWorkOrderStatus.Assigned;
        }
    }

    public void Start(DateTimeOffset now, string actor)
    {
        if (Status is not (MaintenanceWorkOrderStatus.Open or MaintenanceWorkOrderStatus.Assigned))
        {
            throw new DomainException($"Work order {Number} is {Status} and cannot be started.");
        }
        if (AssignedTechnician is null)
        {
            AssignedTechnician = actor;
            AssignedAtUtc = now;
        }
        StartedAtUtc ??= now;
        Status = MaintenanceWorkOrderStatus.InProgress;
    }

    public void Hold(string reason)
    {
        if (Status != MaintenanceWorkOrderStatus.InProgress)
        {
            throw new DomainException($"Work order {Number} is {Status}; only work in progress can be put on hold.");
        }
        HoldReason = Guard.Required(reason, "Hold reason", 500);
        Status = MaintenanceWorkOrderStatus.OnHold;
    }

    public void Resume()
    {
        if (Status != MaintenanceWorkOrderStatus.OnHold)
        {
            throw new DomainException($"Work order {Number} is not on hold.");
        }
        HoldReason = null;
        Status = MaintenanceWorkOrderStatus.InProgress;
    }

    /// <summary>Marks a checklist step as done. A measurement outside the step's limits is recorded as not OK.</summary>
    public MaintenanceWorkOrderTask RecordTask(Guid taskId, decimal? measuredValue, string? remark, DateTimeOffset now, string actor)
    {
        EnsureInProgress();
        var task = GetTask(taskId);
        task.Record(measuredValue, remark, now, actor);
        return task;
    }

    /// <summary>Records spare parts taken for this order (the stock issue is posted by the inventory module).</summary>
    public MaintenanceSparePartUse UseSparePart(Guid materialId, decimal quantity, Guid? lotId)
    {
        EnsureInProgress();
        Guard.Positive(quantity, "Quantity");
        var sparePart = _spareParts.FirstOrDefault(existing => existing.MaterialId == materialId);
        if (sparePart is null)
        {
            sparePart = new MaintenanceSparePartUse(Id, materialId, 0);
            _spareParts.Add(sparePart);
        }
        sparePart.AddUse(quantity, lotId);
        return sparePart;
    }

    public MaintenanceLaborEntry AddLabor(string technician, int minutes, DateOnly workedOn, string? note, DateTimeOffset now)
    {
        if (Status is not (MaintenanceWorkOrderStatus.InProgress
            or MaintenanceWorkOrderStatus.OnHold
            or MaintenanceWorkOrderStatus.Completed))
        {
            throw new DomainException($"Work order {Number} is {Status}; labor can be booked once work has started and until it is closed.");
        }
        if (minutes <= 0 || minutes > 24 * 60)
        {
            throw new DomainException("Labor must be between 1 minute and 24 hours per entry.");
        }
        var laborEntry = new MaintenanceLaborEntry(Id, technician, minutes, workedOn, note, now);
        _laborEntries.Add(laborEntry);
        return laborEntry;
    }

    /// <summary>
    /// Finishes the work. Every checklist step must be done. Breakdowns need a cause and the time the asset was
    /// back in service (defaults to now).
    /// </summary>
    public void Complete(MaintenanceCompletionData completionData, DateTimeOffset now, string actor)
    {
        EnsureInProgress();
        var openTasks = _tasks.Where(task => !task.IsDone).ToList();
        if (openTasks.Count > 0)
        {
            throw new DomainException($"Work order {Number} still has {openTasks.Count} open task(s); record them before completing.");
        }
        var restoredAtUtc = completionData.RestoredAtUtc ?? now;
        if (restoredAtUtc > now)
        {
            throw new DomainException("The restore time cannot be in the future.");
        }
        if (FailureStartedAtUtc is { } failureStartedAtUtc && restoredAtUtc < failureStartedAtUtc)
        {
            throw new DomainException("The asset cannot be back in service before it failed.");
        }
        if (Type == MaintenanceType.Breakdown && string.IsNullOrWhiteSpace(completionData.Cause))
        {
            throw new DomainException("A breakdown needs a cause before it can be completed.");
        }
        FailureCode = Guard.Optional(completionData.FailureCode, "Failure code", 50)?.ToUpperInvariant();
        Cause = Guard.Optional(completionData.Cause, "Cause", 1000);
        Remedy = Guard.Optional(completionData.Remedy, "Remedy", 1000);
        CompletionNotes = Guard.Optional(completionData.Notes, "Notes", 2000);
        RestoredAtUtc = restoredAtUtc;
        CompletedAtUtc = now;
        CompletedBy = actor;
        Status = MaintenanceWorkOrderStatus.Completed;
    }

    /// <summary>
    /// The supervisor's closure after checking the work. Segregation of duties: the person who completed the work
    /// cannot close it.
    /// </summary>
    public void Close(DateTimeOffset now, string actor)
    {
        if (Status != MaintenanceWorkOrderStatus.Completed)
        {
            throw new DomainException($"Work order {Number} is {Status}; only completed work can be closed.");
        }
        if (string.Equals(CompletedBy, actor, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who completed the work cannot also close it; another person must check it.");
        }
        ClosedAtUtc = now;
        ClosedBy = actor;
        Status = MaintenanceWorkOrderStatus.Closed;
    }

    /// <summary>Sends completed work back to the technician (the check found a problem).</summary>
    public void Reopen(string reason)
    {
        if (Status != MaintenanceWorkOrderStatus.Completed)
        {
            throw new DomainException($"Work order {Number} is {Status}; only completed work can be reopened.");
        }
        HoldReason = Guard.Required(reason, "Reason", 500);
        CompletedAtUtc = null;
        CompletedBy = null;
        RestoredAtUtc = null;
        Status = MaintenanceWorkOrderStatus.InProgress;
    }

    public void Cancel(string reason, DateTimeOffset now, string actor)
    {
        if (!IsOpen)
        {
            throw new DomainException($"Work order {Number} is {Status} and cannot be cancelled.");
        }
        if (_spareParts.Any(sparePart => sparePart.UsedQuantity > 0))
        {
            throw new DomainException("Spare parts were already used on this work order; complete it instead of cancelling.");
        }
        CancelReason = Guard.Required(reason, "Cancel reason", 500);
        ClosedAtUtc = now;
        ClosedBy = actor;
        Status = MaintenanceWorkOrderStatus.Cancelled;
    }

    private MaintenanceWorkOrderTask GetTask(Guid taskId)
    {
        return _tasks.FirstOrDefault(task => task.Id == taskId)
            ?? throw new DomainException("Task not found on this work order.");
    }

    private void EnsureEditable()
    {
        if (!IsOpen)
        {
            throw new DomainException($"Work order {Number} is {Status} and can no longer be changed.");
        }
    }

    private void EnsureInProgress()
    {
        if (Status != MaintenanceWorkOrderStatus.InProgress)
        {
            throw new DomainException($"Work order {Number} is {Status}; start (or resume) it first.");
        }
    }
}

public class MaintenanceWorkOrderTask : Entity
{
    private MaintenanceWorkOrderTask() { }

    internal MaintenanceWorkOrderTask(Guid maintenanceWorkOrderId, int sequence, MaintenanceTaskData taskData)
    {
        MaintenanceWorkOrderId = maintenanceWorkOrderId;
        Sequence = sequence;
        Description = Guard.Required(taskData.Description, "Task description", 500);
        RequiresMeasurement = taskData.RequiresMeasurement;
        Unit = taskData.RequiresMeasurement ? Guard.Optional(taskData.Unit, "Unit", 30) : null;
        LowerLimit = taskData.RequiresMeasurement ? taskData.LowerLimit : null;
        UpperLimit = taskData.RequiresMeasurement ? taskData.UpperLimit : null;
    }

    public Guid MaintenanceWorkOrderId { get; private set; }
    public int Sequence { get; private set; }
    public string Description { get; private set; } = default!;
    public bool RequiresMeasurement { get; private set; }
    public string? Unit { get; private set; }
    public decimal? LowerLimit { get; private set; }
    public decimal? UpperLimit { get; private set; }
    public bool IsDone { get; private set; }
    public decimal? MeasuredValue { get; private set; }
    /// <summary>False when the measured value is outside the limits.</summary>
    public bool? IsWithinLimits { get; private set; }
    public string? Remark { get; private set; }
    public DateTimeOffset? DoneAtUtc { get; private set; }
    public string? DoneBy { get; private set; }

    internal void Record(decimal? measuredValue, string? remark, DateTimeOffset now, string actor)
    {
        if (RequiresMeasurement && measuredValue is null)
        {
            throw new DomainException($"Task '{Description}' needs a measured value.");
        }
        bool? isWithinLimits = null;
        if (RequiresMeasurement && measuredValue is { } value)
        {
            var aboveLower = LowerLimit is not { } lowerLimit || value >= lowerLimit;
            var belowUpper = UpperLimit is not { } upperLimit || value <= upperLimit;
            isWithinLimits = aboveLower && belowUpper;
        }
        if (isWithinLimits == false && string.IsNullOrWhiteSpace(remark))
        {
            throw new DomainException($"Task '{Description}': the value is outside the limits; add a remark on what was done.");
        }
        MeasuredValue = RequiresMeasurement ? measuredValue : null;
        IsWithinLimits = isWithinLimits;
        Remark = Guard.Optional(remark, "Remark", 1000);
        IsDone = true;
        DoneAtUtc = now;
        DoneBy = actor;
    }
}

/// <summary>A spare part planned for and used on a work order.</summary>
public class MaintenanceSparePartUse : Entity
{
    private MaintenanceSparePartUse() { }

    internal MaintenanceSparePartUse(Guid maintenanceWorkOrderId, Guid materialId, decimal plannedQuantity)
    {
        MaintenanceWorkOrderId = maintenanceWorkOrderId;
        MaterialId = materialId;
        PlannedQuantity = plannedQuantity;
    }

    public Guid MaintenanceWorkOrderId { get; private set; }
    public Guid MaterialId { get; private set; }
    public decimal PlannedQuantity { get; private set; }
    public decimal UsedQuantity { get; private set; }
    /// <summary>The lot of the last issue, when the part is lot-managed.</summary>
    public Guid? LastLotId { get; private set; }

    internal void AddUse(decimal quantity, Guid? lotId)
    {
        UsedQuantity += quantity;
        if (lotId is not null)
        {
            LastLotId = lotId;
        }
    }
}

public class MaintenanceLaborEntry : Entity
{
    private MaintenanceLaborEntry() { }

    internal MaintenanceLaborEntry(
        Guid maintenanceWorkOrderId,
        string technician,
        int minutes,
        DateOnly workedOn,
        string? note,
        DateTimeOffset recordedAtUtc)
    {
        MaintenanceWorkOrderId = maintenanceWorkOrderId;
        Technician = Guard.Required(technician, "Technician", 256);
        Minutes = minutes;
        WorkedOn = workedOn;
        Note = Guard.Optional(note, "Note", 500);
        RecordedAtUtc = recordedAtUtc;
    }

    public Guid MaintenanceWorkOrderId { get; private set; }
    public string Technician { get; private set; } = default!;
    public int Minutes { get; private set; }
    public DateOnly WorkedOn { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
}
