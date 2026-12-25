using MES.Domain.Common;

namespace MES.Domain.SupplierQuality;

public enum SupplierCorrectiveActionStatus
{
    /// <summary>Sent to the supplier, waiting for the response.</summary>
    Open = 1,
    /// <summary>The supplier answered with cause and action; waiting for the review.</summary>
    ResponseReceived = 2,
    Closed = 3,
    Cancelled = 4,
}

/// <summary>
/// A supplier corrective action request (SCAR): a problem found with a supplier's delivery, optionally linked to a
/// nonconformance, with a due date for the supplier's response (root cause and action) and our review of it.
/// </summary>
public class SupplierCorrectiveAction : TenantEntity
{
    private SupplierCorrectiveAction() { }

    public SupplierCorrectiveAction(
        string number,
        Guid supplierId,
        string supplierCode,
        Guid? nonconformanceId,
        string title,
        string? description,
        DateTimeOffset dueAtUtc,
        DateTimeOffset now,
        string requestedBy)
    {
        Number = number;
        SupplierId = supplierId;
        SupplierCode = supplierCode;
        NonconformanceId = nonconformanceId;
        Title = Guard.Required(title, "Title", 200);
        Description = Guard.Optional(description, "Description", 2000);
        if (dueAtUtc <= now)
        {
            throw new DomainException("The due date must be in the future.");
        }
        DueAtUtc = dueAtUtc;
        RequestedAtUtc = now;
        RequestedBy = requestedBy;
        Status = SupplierCorrectiveActionStatus.Open;
    }

    public string Number { get; private set; } = default!;
    public Guid SupplierId { get; private set; }
    public string SupplierCode { get; private set; } = default!;
    public Guid? NonconformanceId { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public SupplierCorrectiveActionStatus Status { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public string RequestedBy { get; private set; } = default!;
    public DateTimeOffset DueAtUtc { get; private set; }
    public string? RootCause { get; private set; }
    public string? SupplierAction { get; private set; }
    public DateTimeOffset? ResponseReceivedAtUtc { get; private set; }
    public bool? WasEffective { get; private set; }
    public string? ClosingComment { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }

    public bool IsFinished => Status is SupplierCorrectiveActionStatus.Closed or SupplierCorrectiveActionStatus.Cancelled;

    public bool IsOverdue(DateTimeOffset now) => Status == SupplierCorrectiveActionStatus.Open && now > DueAtUtc;

    public void RecordResponse(string rootCause, string supplierAction, DateTimeOffset now)
    {
        if (Status is not (SupplierCorrectiveActionStatus.Open or SupplierCorrectiveActionStatus.ResponseReceived))
        {
            throw new DomainException($"{Number} is {Status}; a response can no longer be recorded.");
        }
        RootCause = Guard.Required(rootCause, "Root cause", 2000);
        SupplierAction = Guard.Required(supplierAction, "Supplier action", 2000);
        ResponseReceivedAtUtc = now;
        Status = SupplierCorrectiveActionStatus.ResponseReceived;
    }

    /// <summary>Closes after reviewing the response; a response that did not work is closed as not effective.</summary>
    public void Close(bool wasEffective, string? comment, DateTimeOffset now, string closedBy)
    {
        if (Status != SupplierCorrectiveActionStatus.ResponseReceived)
        {
            throw new DomainException($"{Number} can only be closed after the supplier's response is recorded.");
        }
        if (!wasEffective && string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A comment is needed when the action was not effective.");
        }
        WasEffective = wasEffective;
        ClosingComment = Guard.Optional(comment, "Comment", 1000);
        ClosedBy = closedBy;
        ClosedAtUtc = now;
        Status = SupplierCorrectiveActionStatus.Closed;
    }

    public void Cancel(string reason, DateTimeOffset now, string cancelledBy)
    {
        if (IsFinished)
        {
            throw new DomainException($"{Number} is already {Status}.");
        }
        ClosingComment = Guard.Required(reason, "Reason", 1000);
        ClosedBy = cancelledBy;
        ClosedAtUtc = now;
        Status = SupplierCorrectiveActionStatus.Cancelled;
    }
}
