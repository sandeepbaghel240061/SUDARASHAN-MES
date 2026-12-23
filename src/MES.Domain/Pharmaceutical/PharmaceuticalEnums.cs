namespace MES.Domain.Pharmaceutical;

/// <summary>What a signature means (21 CFR Part 11 requires the meaning to be recorded with every signature).</summary>
public enum SignatureMeaning
{
    Authored = 1,
    Reviewed = 2,
    Approved = 3,
    Released = 4,
    Rejected = 5,
    Witnessed = 6,
}

public enum BatchReviewStatus
{
    /// <summary>Opened; the checklist is being worked through.</summary>
    Open = 1,
    /// <summary>All items are done; waiting for the quality release decision.</summary>
    ReadyForRelease = 2,
    /// <summary>The batch is released (signed). Final.</summary>
    Released = 3,
    /// <summary>The batch is rejected (signed). Final.</summary>
    Rejected = 4,
}

public enum BatchReviewItemKind
{
    /// <summary>A fixed question of the review checklist.</summary>
    Checklist = 1,
    /// <summary>Found by the system: an open nonconformance or an inspection lot without decision.</summary>
    Exception = 2,
    /// <summary>Added by the reviewer.</summary>
    Manual = 3,
}

public enum BatchReviewItemResult
{
    /// <summary>Not yet looked at.</summary>
    Pending = 1,
    /// <summary>Checked and in order.</summary>
    Conforming = 2,
    /// <summary>A problem. Blocks release until it is resolved.</summary>
    Exception = 3,
    /// <summary>A problem that is explained and closed (comment required).</summary>
    Resolved = 4,
}
