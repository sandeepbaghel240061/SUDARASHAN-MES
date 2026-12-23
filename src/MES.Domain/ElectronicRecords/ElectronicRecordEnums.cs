namespace MES.Domain.ElectronicRecords;

/// <summary>The kind of value an electronic record field holds.</summary>
public enum EmrFieldType
{
    Integer = 0,
    String = 1,
    Decimal = 2,
    DateTime = 3,
    Boolean = 4,
}

/// <summary>
/// Status of an electronic manufacturing record header. Blocked is set by the system while signatures that must
/// be signed before production may continue are still open; it cannot be chosen by a user.
/// </summary>
public enum EmrHeaderStatus
{
    Open = 0,
    Blocked = 1,
    Completed = 2,
    Closed = 3,
    Cancelled = 4,
}

public enum EmrRecordStatus
{
    Active = 0,
    Cancelled = 1,
}

/// <summary>
/// When a signature is due. An inline signature is required before the transaction continues (it blocks
/// production); a delayed signature may be given after the data were saved.
/// </summary>
public enum EmrSignatureTimeline
{
    Inline = 0,
    Delayed = 1,
}

public enum EmrSignatureStatus
{
    Pending = 0,
    Signed = 1,
    Cancelled = 2,
}

/// <summary>What an entry of the history of a record header describes.</summary>
public enum EmrAnnotationKind
{
    Comment = 0,
    StatusChange = 1,
    RecordCancelled = 2,
    RecordReactivated = 3,
    FieldCorrection = 4,
    SignatureRequested = 5,
    SignatureCancelled = 6,
}
