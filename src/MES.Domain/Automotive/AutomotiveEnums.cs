namespace MES.Domain.Automotive;

public enum FmeaType
{
    /// <summary>Design FMEA (DFMEA): how the product design can fail.</summary>
    Design = 1,
    /// <summary>Process FMEA (PFMEA): how the manufacturing process can fail.</summary>
    Process = 2,
}

public enum FmeaStatus
{
    /// <summary>Being written; lines can be added, changed and removed.</summary>
    Draft = 1,
    /// <summary>Approved and frozen. Only the actions taken against the risks can still be recorded.</summary>
    Released = 2,
    /// <summary>Replaced by a newer study. Final.</summary>
    Obsolete = 3,
}

/// <summary>How urgently a failure mode needs action.</summary>
public enum ActionPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
}

public enum PpapSubmissionLevel
{
    /// <summary>Warrant only.</summary>
    Level1 = 1,
    /// <summary>Warrant with product samples and limited supporting data.</summary>
    Level2 = 2,
    /// <summary>Warrant with product samples and complete supporting data.</summary>
    Level3 = 3,
    /// <summary>Warrant and other requirements as defined by the customer.</summary>
    Level4 = 4,
    /// <summary>Warrant with samples and complete supporting data, reviewed at the supplier's site.</summary>
    Level5 = 5,
}

public enum PpapReason
{
    NewPart = 1,
    EngineeringChange = 2,
    ToolingChange = 3,
    ProcessChange = 4,
    SupplierOrSourceChange = 5,
    CorrectionOfDiscrepancy = 6,
    Other = 9,
}

public enum PpapStatus
{
    /// <summary>Being prepared; elements are collected.</summary>
    Draft = 1,
    /// <summary>Sent to the customer; waiting for the decision.</summary>
    Submitted = 2,
    /// <summary>Customer approved. Production parts may be shipped.</summary>
    Approved = 3,
    /// <summary>Customer allows shipping for a limited time while open issues are closed.</summary>
    InterimApproved = 4,
    /// <summary>Customer rejected the submission. Final; start a new submission.</summary>
    Rejected = 5,
}

/// <summary>The 18 elements of a PPAP submission (AIAG PPAP, fourth edition).</summary>
public enum PpapElementType
{
    DesignRecords = 1,
    EngineeringChangeDocuments = 2,
    CustomerEngineeringApproval = 3,
    DesignFmea = 4,
    ProcessFlowDiagram = 5,
    ProcessFmea = 6,
    ControlPlan = 7,
    MeasurementSystemAnalysis = 8,
    DimensionalResults = 9,
    MaterialPerformanceTestResults = 10,
    InitialProcessStudies = 11,
    QualifiedLaboratoryDocumentation = 12,
    AppearanceApprovalReport = 13,
    SampleProducts = 14,
    MasterSample = 15,
    CheckingAids = 16,
    CustomerSpecificRequirements = 17,
    PartSubmissionWarrant = 18,
}

public enum PpapElementStatus
{
    /// <summary>Not yet prepared.</summary>
    Pending = 1,
    /// <summary>Prepared and attached to the submission.</summary>
    Provided = 2,
    /// <summary>The customer accepted it.</summary>
    Accepted = 3,
    /// <summary>The customer rejected it.</summary>
    Rejected = 4,
    /// <summary>Does not apply to this part (a reason is recorded).</summary>
    NotApplicable = 5,
}
