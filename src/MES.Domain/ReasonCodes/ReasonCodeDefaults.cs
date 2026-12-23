using MES.Domain.Quality;

namespace MES.Domain.ReasonCodes;

/// <summary>One entry of the starter catalog.</summary>
public sealed record ReasonCodeSpec(
    string Code,
    string Name,
    ReasonCategory Category,
    ReasonContext[] Contexts,
    DefectSeverity Severity = DefectSeverity.Major,
    bool RequiresComment = false,
    string? ParentCode = null,
    ReasonQualityAction QualityAction = ReasonQualityAction.None,
    decimal QualityMinimumQuantity = 0);

/// <summary>
/// The starter catalog that a new installation can load (and the demo data uses). Groups come before their
/// children, so the list can be created in order. Plants are expected to adapt it.
/// </summary>
public static class ReasonCodeDefaults
{
    private static readonly ReasonContext[] ScrapContexts = [ReasonContext.ScrapReport];
    private static readonly ReasonContext[] ReworkContexts = [ReasonContext.ReworkReport];
    private static readonly ReasonContext[] DowntimeContexts = [ReasonContext.MachineDowntime];
    private static readonly ReasonContext[] HoldContexts =
        [ReasonContext.OrderHold, ReasonContext.OperationPause, ReasonContext.MaintenanceHold, ReasonContext.LotStatusChange];
    private static readonly ReasonContext[] CancelContexts =
        [ReasonContext.OrderCancel, ReasonContext.OrderShortClose, ReasonContext.MaintenanceCancel];
    private static readonly ReasonContext[] MaterialContexts =
        [ReasonContext.LotStatusChange, ReasonContext.NonconformanceReport, ReasonContext.InspectionDecision, ReasonContext.ModelDefect];
    private static readonly ReasonContext[] DefectContexts =
        [ReasonContext.NonconformanceReport, ReasonContext.InspectionDecision, ReasonContext.ScrapReport, ReasonContext.ReworkReport, ReasonContext.ModelDefect];

    public static IReadOnlyList<ReasonCodeSpec> Specifications { get; } =
    [
        // Scrap
        new("SCRAP", "Scrap", ReasonCategory.Scrap, ScrapContexts),
        new("SCRAP-MATERIAL", "Material defect found in production", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Major, false, "SCRAP", ReasonQualityAction.RaiseNonconformanceAndBlockLot),
        new("SCRAP-DIMENSION", "Dimension out of tolerance", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Major, false, "SCRAP", ReasonQualityAction.RaiseNonconformance, 5),
        new("SCRAP-SURFACE", "Surface defect (scratch, dent, stain)", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Minor, false, "SCRAP"),
        new("SCRAP-SETUP", "Setup or first-piece scrap", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Minor, false, "SCRAP"),
        new("SCRAP-TOOL", "Tool wear or tool breakage", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Major, false, "SCRAP"),
        new("SCRAP-OPERATOR", "Handling or operator error", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Minor, false, "SCRAP"),
        new("SCRAP-OTHER", "Other scrap (comment required)", ReasonCategory.Scrap, ScrapContexts, DefectSeverity.Minor, true, "SCRAP"),

        // Rework
        new("REWORK", "Rework", ReasonCategory.Rework, ReworkContexts),
        new("REWORK-SURFACE", "Surface finish to be repaired", ReasonCategory.Rework, ReworkContexts, DefectSeverity.Minor, false, "REWORK"),
        new("REWORK-DIMENSION", "Dimension can be corrected", ReasonCategory.Rework, ReworkContexts, DefectSeverity.Major, false, "REWORK"),
        new("REWORK-ASSEMBLY", "Assembly error", ReasonCategory.Rework, ReworkContexts, DefectSeverity.Major, false, "REWORK"),
        new("REWORK-OTHER", "Other rework (comment required)", ReasonCategory.Rework, ReworkContexts, DefectSeverity.Minor, true, "REWORK"),

        // Machine downtime
        new("DOWNTIME", "Machine downtime", ReasonCategory.Downtime, DowntimeContexts),
        new("DT-BREAKDOWN", "Breakdown", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Major, false, "DOWNTIME"),
        new("DT-TOOLCHANGE", "Tool change", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-SETUP", "Changeover or setup", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-NO-MATERIAL", "Waiting for material", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-NO-OPERATOR", "No operator", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-QUALITY", "Stopped for a quality problem", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Major, false, "DOWNTIME", ReasonQualityAction.RaiseNonconformance, 0),
        new("DT-PLANNED-MAINT", "Planned maintenance", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-BREAK", "Break", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, false, "DOWNTIME"),
        new("DT-OTHER", "Other stop (comment required)", ReasonCategory.Downtime, DowntimeContexts, DefectSeverity.Minor, true, "DOWNTIME"),

        // Holds and pauses
        new("HOLD", "Hold or pause", ReasonCategory.Hold, HoldContexts),
        new("HOLD-MATERIAL", "Material shortage", ReasonCategory.Hold, HoldContexts, DefectSeverity.Minor, false, "HOLD"),
        new("HOLD-QUALITY", "Quality concern", ReasonCategory.Hold, HoldContexts, DefectSeverity.Major, false, "HOLD", ReasonQualityAction.RaiseNonconformance),
        new("HOLD-ENGINEERING", "Waiting for an engineering decision", ReasonCategory.Hold, HoldContexts, DefectSeverity.Minor, false, "HOLD"),
        new("HOLD-CUSTOMER", "Customer request", ReasonCategory.Hold, HoldContexts, DefectSeverity.Minor, false, "HOLD"),
        new("HOLD-SPARE-PARTS", "Waiting for spare parts", ReasonCategory.Hold, HoldContexts, DefectSeverity.Minor, false, "HOLD"),
        new("HOLD-OTHER", "Other hold (comment required)", ReasonCategory.Hold, HoldContexts, DefectSeverity.Minor, true, "HOLD"),

        // Cancel and short close
        new("CANCEL", "Cancellation", ReasonCategory.Cancellation, CancelContexts),
        new("CANCEL-DEMAND", "Demand cancelled or changed", ReasonCategory.Cancellation, CancelContexts, DefectSeverity.Minor, false, "CANCEL"),
        new("CANCEL-ERROR", "Created in error or duplicate", ReasonCategory.Cancellation, CancelContexts, DefectSeverity.Minor, false, "CANCEL"),
        new("CANCEL-SHORTAGE", "Short closed: material shortage", ReasonCategory.Cancellation, CancelContexts, DefectSeverity.Minor, false, "CANCEL"),
        new("CANCEL-YIELD", "Short closed: yield loss", ReasonCategory.Cancellation, CancelContexts, DefectSeverity.Major, false, "CANCEL"),
        new("CANCEL-OTHER", "Other (comment required)", ReasonCategory.Cancellation, CancelContexts, DefectSeverity.Minor, true, "CANCEL"),

        // Material rejects
        new("MATERIAL", "Material reject", ReasonCategory.MaterialReject, MaterialContexts),
        new("MAT-SUPPLIER-DEFECT", "Supplier defect", ReasonCategory.MaterialReject, MaterialContexts, DefectSeverity.Major, false, "MATERIAL", ReasonQualityAction.RaiseNonconformanceAndBlockLot),
        new("MAT-DAMAGED", "Damaged in transport or storage", ReasonCategory.MaterialReject, MaterialContexts, DefectSeverity.Major, false, "MATERIAL", ReasonQualityAction.RaiseNonconformance),
        new("MAT-EXPIRED", "Expired", ReasonCategory.MaterialReject, MaterialContexts, DefectSeverity.Minor, false, "MATERIAL"),
        new("MAT-WRONG-SPEC", "Wrong specification", ReasonCategory.MaterialReject, MaterialContexts, DefectSeverity.Major, false, "MATERIAL", ReasonQualityAction.RaiseNonconformanceAndBlockLot),
        new("MAT-CONTAMINATED", "Contaminated", ReasonCategory.MaterialReject, MaterialContexts, DefectSeverity.Critical, false, "MATERIAL", ReasonQualityAction.RaiseNonconformanceAndBlockLot),

        // Maintenance
        new("MAINT", "Maintenance cause", ReasonCategory.Maintenance, [ReasonContext.MaintenanceHold, ReasonContext.MaintenanceCancel]),
        new("MAINT-DUPLICATE", "Duplicate work order", ReasonCategory.Maintenance, [ReasonContext.MaintenanceCancel], DefectSeverity.Minor, false, "MAINT"),
        new("MAINT-NOT-NEEDED", "No longer needed", ReasonCategory.Maintenance, [ReasonContext.MaintenanceCancel], DefectSeverity.Minor, false, "MAINT"),
        new("MAINT-WAIT-PARTS", "Waiting for parts", ReasonCategory.Maintenance, [ReasonContext.MaintenanceHold], DefectSeverity.Minor, false, "MAINT"),
        new("MAINT-WAIT-ACCESS", "Waiting for machine access", ReasonCategory.Maintenance, [ReasonContext.MaintenanceHold], DefectSeverity.Minor, false, "MAINT"),

        // Defects found by quality
        new("DEFECT", "Defect", ReasonCategory.Defect, DefectContexts),
        new("DEF-SURFACE", "Surface defect", ReasonCategory.Defect, DefectContexts, DefectSeverity.Minor, false, "DEFECT"),
        new("DEF-DIMENSION", "Dimension out of tolerance", ReasonCategory.Defect, DefectContexts, DefectSeverity.Major, false, "DEFECT"),
        new("DEF-FUNCTION", "Function test failed", ReasonCategory.Defect, DefectContexts, DefectSeverity.Critical, false, "DEFECT"),
        new("DEF-LABEL", "Label or marking error", ReasonCategory.Defect, DefectContexts, DefectSeverity.Minor, false, "DEFECT"),
        new("DEF-DOCUMENT", "Documentation missing or wrong", ReasonCategory.Defect, DefectContexts, DefectSeverity.Minor, false, "DEFECT"),
    ];
}
