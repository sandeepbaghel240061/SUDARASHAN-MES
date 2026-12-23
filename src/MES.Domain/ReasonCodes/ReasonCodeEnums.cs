namespace MES.Domain.ReasonCodes;

/// <summary>What kind of event a reason code explains. The category groups codes in the catalog and in the Pareto charts.</summary>
public enum ReasonCategory
{
    Scrap = 1,
    Rework = 2,
    /// <summary>A defect found by an inspection or a person (quality).</summary>
    Defect = 3,
    Nonconformance = 4,
    /// <summary>A machine stop or a loss of line time.</summary>
    Downtime = 5,
    /// <summary>A hold, a pause or a block of an order, an operation or a lot.</summary>
    Hold = 6,
    /// <summary>Cancelling or closing something short.</summary>
    Cancellation = 7,
    /// <summary>Material rejected or blocked (supplier, storage, handling).</summary>
    MaterialReject = 8,
    /// <summary>The cause of a maintenance job or a stop of maintenance work.</summary>
    Maintenance = 9,
    Deviation = 10,
    EngineeringChange = 11,
    Other = 12,
}

/// <summary>
/// Where in the application a reason is asked for. A reason code lists the contexts in which it may be chosen, so
/// a machine stop code cannot be used to scrap a part.
/// </summary>
public enum ReasonContext
{
    /// <summary>Scrap quantity in a production report.</summary>
    ScrapReport = 1,
    /// <summary>Rework quantity in a production report.</summary>
    ReworkReport = 2,
    OrderHold = 3,
    OrderCancel = 4,
    /// <summary>Completing an order with open operations.</summary>
    OrderShortClose = 5,
    OperationPause = 6,
    /// <summary>A period in which a machine was down or idle.</summary>
    MachineDowntime = 7,
    /// <summary>A material lot blocked, rejected or put back to quarantine.</summary>
    LotStatusChange = 8,
    MaintenanceHold = 9,
    MaintenanceCancel = 10,
    NonconformanceReport = 11,
    InspectionDecision = 12,
    /// <summary>A defect recorded on a part of a 3D model (module quality defects on 3D models).</summary>
    ModelDefect = 13,
}

/// <summary>What the quality module does when this reason is recorded.</summary>
public enum ReasonQualityAction
{
    /// <summary>Nothing: the reason is only counted.</summary>
    None = 0,
    /// <summary>A nonconformance report is raised and linked to the event.</summary>
    RaiseNonconformance = 1,
    /// <summary>A nonconformance report is raised and the material lot of the event is blocked as containment.</summary>
    RaiseNonconformanceAndBlockLot = 2,
}

/// <summary>The measure used to rank reasons in a Pareto analysis.</summary>
public enum ReasonMeasure
{
    /// <summary>Number of times the reason was recorded.</summary>
    Occurrences = 1,
    /// <summary>Sum of the quantities (scrap, rework, affected material).</summary>
    Quantity = 2,
    /// <summary>Sum of the minutes (machine downtime).</summary>
    Minutes = 3,
}

/// <summary>Which module asks for the reason in a context.</summary>
public static class ReasonContextModules
{
    public static string ModuleOf(ReasonContext context)
    {
        return context switch
        {
            ReasonContext.ScrapReport or ReasonContext.ReworkReport or ReasonContext.OrderHold
                or ReasonContext.OrderCancel or ReasonContext.OrderShortClose or ReasonContext.OperationPause => "Production",
            ReasonContext.MachineDowntime => "Machines",
            ReasonContext.LotStatusChange => "Material and traceability",
            ReasonContext.MaintenanceHold or ReasonContext.MaintenanceCancel => "Maintenance",
            ReasonContext.NonconformanceReport or ReasonContext.InspectionDecision or ReasonContext.ModelDefect => "Quality",
            _ => "Other",
        };
    }
}
