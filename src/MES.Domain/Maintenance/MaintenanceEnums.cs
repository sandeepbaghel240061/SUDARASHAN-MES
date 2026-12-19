namespace MES.Domain.Maintenance;

/// <summary>Why maintenance work is done.</summary>
public enum MaintenanceType
{
    /// <summary>Planned work at a fixed calendar or usage interval, before anything fails.</summary>
    Preventive = 1,
    /// <summary>Planned work triggered by a measured condition (a meter or counter reaching its limit).</summary>
    Predictive = 2,
    /// <summary>Unplanned repair after the asset stopped working.</summary>
    Breakdown = 3,
    /// <summary>Repair of a defect found while the asset still runs (it did not stop production).</summary>
    Corrective = 4,
    /// <summary>Calibration of a measuring device, gauge or torque tool against a reference standard.</summary>
    Calibration = 5,
    /// <summary>Routine inspection or check without repair.</summary>
    Inspection = 6,
}

public enum MaintenancePriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Emergency = 4,
}

/// <summary>Life cycle of a maintenance work order.</summary>
public enum MaintenanceWorkOrderStatus
{
    /// <summary>Reported or generated; nobody is assigned yet.</summary>
    Open = 1,
    /// <summary>A technician is assigned.</summary>
    Assigned = 2,
    /// <summary>Work has started; the asset is under maintenance.</summary>
    InProgress = 3,
    /// <summary>Work is interrupted (waiting for spare parts, for a production window, for an external service).</summary>
    OnHold = 4,
    /// <summary>The technician finished the work; the asset is back in service. Waiting for the supervisor's closure.</summary>
    Completed = 5,
    /// <summary>Checked and closed by a supervisor. No further changes.</summary>
    Closed = 6,
    Cancelled = 7,
}

/// <summary>What makes a maintenance plan due.</summary>
public enum MaintenanceTrigger
{
    /// <summary>Every N days.</summary>
    Calendar = 1,
    /// <summary>Every N units of usage (tool uses, operating hours, strokes) read from a meter.</summary>
    Usage = 2,
    /// <summary>Whichever of the calendar interval and the usage interval comes first.</summary>
    CalendarOrUsage = 3,
}

/// <summary>Outcome of a calibration.</summary>
public enum CalibrationResult
{
    /// <summary>Every point was within tolerance as found; nothing was adjusted.</summary>
    Pass = 1,
    /// <summary>At least one point was out of tolerance as found, but every point is within tolerance after adjustment.
    /// Product measured with the device since its last good calibration may be affected.</summary>
    PassAfterAdjustment = 2,
    /// <summary>At least one point is still out of tolerance after adjustment. The device must not be used.</summary>
    Fail = 3,
}
