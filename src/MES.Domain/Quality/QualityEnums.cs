namespace MES.Domain.Quality;

/// <summary>Where in the material flow an inspection takes place.</summary>
public enum InspectionType
{
    /// <summary>Goods received from a supplier, before the lot is released for use.</summary>
    Incoming = 1,
    /// <summary>During production, against a production order.</summary>
    InProcess = 2,
    /// <summary>Finished goods produced by an order, before the lot is released.</summary>
    Final = 3,
}

/// <summary>How an inspection characteristic is checked.</summary>
public enum CharacteristicType
{
    /// <summary>A measured value checked against lower and upper specification limits.</summary>
    Variable = 1,
    /// <summary>Counted pass / fail (number of defective units in the sample).</summary>
    Attribute = 2,
    /// <summary>Visual pass / fail, counted like an attribute.</summary>
    Visual = 3,
}

/// <summary>Seriousness of a defect (for example per IATF 16949 or the customer's classification).</summary>
public enum DefectSeverity
{
    /// <summary>Safety or legal risk, or the product cannot be used. Characteristics of this class accept no defects.</summary>
    Critical = 1,
    /// <summary>Likely to cause failure or to reduce usability noticeably.</summary>
    Major = 2,
    /// <summary>Unlikely to reduce usability.</summary>
    Minor = 3,
}

/// <summary>How the sample size of an inspection is determined from the lot size.</summary>
public enum SamplingMethod
{
    /// <summary>Every unit of the lot is inspected (100 % inspection).</summary>
    FullInspection = 1,
    /// <summary>The same number of units for every lot (capped at the lot size).</summary>
    FixedSampleSize = 2,
    /// <summary>A percentage of the lot size, rounded up, at least one unit.</summary>
    Percentage = 3,
    /// <summary>A table of lot-size ranges, each with its sample size and acceptance number (for example ISO 2859-1 / ANSI Z1.4).</summary>
    LotSizeTable = 4,
}

/// <summary>Life cycle of an inspection plan version.</summary>
public enum InspectionPlanStatus
{
    /// <summary>Being prepared; can be changed, not used.</summary>
    Draft = 1,
    /// <summary>In use for new inspection lots. Cannot be changed; create a new version instead.</summary>
    Released = 2,
    /// <summary>Replaced by a newer version or withdrawn.</summary>
    Obsolete = 3,
}

/// <summary>Progress of an inspection lot.</summary>
public enum InspectionLotStatus
{
    /// <summary>Created, no result recorded yet.</summary>
    Open = 1,
    /// <summary>Some results are recorded.</summary>
    InProgress = 2,
    /// <summary>All results are recorded; waiting for the usage decision.</summary>
    ResultsRecorded = 3,
    /// <summary>The usage decision is made. Final.</summary>
    Decided = 4,
    /// <summary>Cancelled without a decision. Final.</summary>
    Cancelled = 5,
}

/// <summary>Outcome of one characteristic or of a whole inspection lot.</summary>
public enum InspectionVerdict
{
    Pass = 1,
    Fail = 2,
}

/// <summary>The quality decision that ends an inspection lot.</summary>
public enum UsageDecision
{
    /// <summary>The lot conforms and is released.</summary>
    Accept = 1,
    /// <summary>The lot does not fully conform but is released under an approved deviation (concession).</summary>
    AcceptWithDeviation = 2,
    /// <summary>The lot is rejected; a nonconformance report is opened.</summary>
    Reject = 3,
}

/// <summary>Where a measurement came from.</summary>
public enum MeasurementSource
{
    /// <summary>A characteristic of an inspection lot.</summary>
    InspectionLot = 1,
    /// <summary>A quality checkpoint of a routing operation, recorded on a production order operation.</summary>
    OperationCheckpoint = 2,
}

/// <summary>Where a nonconformance was found.</summary>
public enum NonconformanceSource
{
    IncomingInspection = 1,
    InProcess = 2,
    FinalInspection = 3,
    /// <summary>Complaint or return from a customer.</summary>
    Customer = 4,
    /// <summary>Reported by or about a supplier outside an incoming inspection.</summary>
    Supplier = 5,
    /// <summary>Found in an internal or external audit.</summary>
    Audit = 6,
    Other = 7,
}

public enum NonconformanceStatus
{
    /// <summary>Reported; containment and investigation under way.</summary>
    Open = 1,
    /// <summary>A disposition is decided; waiting until it is carried out.</summary>
    Dispositioned = 2,
    /// <summary>Done. Final.</summary>
    Closed = 3,
    /// <summary>Raised by mistake. Final.</summary>
    Cancelled = 4,
}

/// <summary>What happens to nonconforming material (material review board decision).</summary>
public enum NonconformanceDisposition
{
    /// <summary>Used as it is under a concession; the lot is released.</summary>
    UseAsIs = 1,
    /// <summary>Reworked to meet the specification (for example with a rework order).</summary>
    Rework = 2,
    /// <summary>Repaired to an acceptable state that still differs from the specification.</summary>
    Repair = 3,
    /// <summary>Scrapped; the lot is rejected.</summary>
    Scrap = 4,
    /// <summary>Sent back to the supplier; the lot is rejected.</summary>
    ReturnToSupplier = 5,
    /// <summary>Downgraded to a lower grade or another use.</summary>
    Regrade = 6,
}

/// <summary>Corrective (an actual problem) or preventive (a potential problem).</summary>
public enum CorrectiveActionType
{
    Corrective = 1,
    Preventive = 2,
}

/// <summary>Life cycle of a CAPA, following the 8D steps.</summary>
public enum CorrectiveActionStatus
{
    /// <summary>D1 to D4: team, problem description, containment, root cause.</summary>
    Investigation = 1,
    /// <summary>D5 and D6: corrective actions chosen and implemented.</summary>
    ActionsInProgress = 2,
    /// <summary>D7 and D8: waiting for the effectiveness check by someone other than the owner.</summary>
    AwaitingVerification = 3,
    /// <summary>Effective and closed. Final.</summary>
    Closed = 4,
    /// <summary>Final.</summary>
    Cancelled = 5,
}

/// <summary>Kind of action in a CAPA.</summary>
public enum CapaActionType
{
    /// <summary>D3: immediate action that protects the customer until the root cause is removed.</summary>
    Containment = 1,
    /// <summary>D5 / D6: removes the root cause.</summary>
    Corrective = 2,
    /// <summary>D7: prevents the same or similar problems elsewhere (standards, FMEA, control plan).</summary>
    Preventive = 3,
}

public enum CapaActionStatus
{
    Open = 1,
    Completed = 2,
    Cancelled = 3,
}

/// <summary>Method used to find a root cause.</summary>
public enum RootCauseMethod
{
    FiveWhy = 1,
    /// <summary>Ishikawa (fishbone) diagram.</summary>
    Ishikawa = 2,
    FaultTree = 3,
    Other = 4,
}

/// <summary>Ishikawa (6M) category of a cause.</summary>
public enum CauseCategory
{
    Man = 1,
    Machine = 2,
    Method = 3,
    Material = 4,
    Measurement = 5,
    Environment = 6,
}
