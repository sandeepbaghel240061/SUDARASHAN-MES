namespace MES.Domain.Production;

/// <summary>
/// How an order is produced and reported. The mode changes the rules the order follows; the execution engine is
/// the same for every mode.
/// </summary>
public enum ManufacturingMode
{
    /// <summary>Individual units (manufacturing order). Quantities are whole numbers.</summary>
    Discrete = 1,
    /// <summary>Rate-based production of the same product on a line; quantities are reported in periods (whole numbers).</summary>
    Repetitive = 2,
    /// <summary>Batch order: a recipe quantity produced as one batch; fractional quantities; batch number required.</summary>
    Batch = 3,
    /// <summary>Continuous process; fractional quantities; batch number required.</summary>
    Process = 4,
    /// <summary>Batch steps upstream, discrete steps downstream; fractional quantities allowed.</summary>
    Hybrid = 5,
}

/// <summary>Where an order comes from. ERP orders keep the quantity and the dates the ERP owns.</summary>
public enum OrderSource
{
    /// <summary>Created in the MES by a planner; fully editable in the MES.</summary>
    Mes = 1,
    /// <summary>Received from the ERP (inbound flow); quantity and dates are changed only by the ERP.</summary>
    Erp = 2,
}

public enum OrderType
{
    /// <summary>Normal production of the product.</summary>
    Standard = 1,
    /// <summary>Repairs units reported as rework on another order, using a rework routing.</summary>
    Rework = 2,
}

public enum OrderStatus
{
    /// <summary>Planned; can still be changed, split or merged. Nothing can be executed.</summary>
    Created = 1,
    /// <summary>Released to the shop floor; operations can be dispatched and started.</summary>
    Released = 2,
    /// <summary>At least one operation has started.</summary>
    InProgress = 3,
    /// <summary>Execution blocked by a supervisor; no operation can start or be confirmed.</summary>
    OnHold = 4,
    /// <summary>All operations are completed or skipped.</summary>
    Completed = 5,
    /// <summary>Technically and commercially closed; no further changes.</summary>
    Closed = 6,
    /// <summary>Cancelled before production (also used for an order merged into another).</summary>
    Cancelled = 7,
}

public enum OperationStatus
{
    /// <summary>Waiting for predecessors (or the order is not released).</summary>
    Pending = 1,
    /// <summary>Can be started.</summary>
    Ready = 2,
    Running = 3,
    Paused = 4,
    Completed = 5,
    /// <summary>Not performed because the order was completed short.</summary>
    Skipped = 6,
}

public enum OrderEventKind
{
    Created = 1,
    Changed = 2,
    Released = 3,
    Held = 4,
    Resumed = 5,
    Split = 6,
    Merged = 7,
    Cancelled = 8,
    Completed = 9,
    Closed = 10,
    Scheduled = 11,
    Dispatched = 12,
    OperationStarted = 13,
    OperationPaused = 14,
    OperationResumed = 15,
    OperationCompleted = 16,
    Confirmed = 17,
    ConfirmationReversed = 18,
    MaterialConsumed = 19,
    ReworkOrdered = 20,
    Reopened = 21,
    Rescheduled = 22,
    PriorityChanged = 23,
    /// <summary>The order was copied to the historical database (ODS).</summary>
    Archived = 24,
}
