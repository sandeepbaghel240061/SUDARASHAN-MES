using MES.Domain.Common;

namespace MES.Domain.Containment;

public enum ContainmentStatus
{
    /// <summary>Actions are still open.</summary>
    Open = 1,
    /// <summary>Every action is done; waiting for the closing decision.</summary>
    Contained = 2,
    Closed = 3,
}

public enum ContainmentActionKind
{
    /// <summary>Block the suspect lot in stock.</summary>
    BlockLot = 1,
    /// <summary>Put the production order on hold.</summary>
    HoldOrder = 2,
    Inspect = 3,
    Sort = 4,
    Notify = 5,
    Other = 6,
}

/// <summary>
/// A containment case: something suspect was found (a lot, an order, a process) and the damage has to be stopped
/// before the cause is solved. The case lists the actions (block the lot, hold the order, inspect, sort, notify)
/// and can only be closed when every action is done.
/// </summary>
public class ContainmentCase : TenantEntity
{
    private readonly List<ContainmentAction> actions = [];

    private ContainmentCase() { }

    public ContainmentCase(
        string number,
        string title,
        string reason,
        string? materialCode,
        string? lotNumber,
        string? productionOrderNumber,
        string openedBy,
        DateTimeOffset now)
    {
        Number = Guard.Code(number, "Number");
        Title = Guard.Required(title, "Title", 200);
        Reason = Guard.Required(reason, "Reason", 1000);
        MaterialCode = Guard.Optional(materialCode, "Material", 50);
        LotNumber = Guard.Optional(lotNumber, "Lot number", 50);
        ProductionOrderNumber = Guard.Optional(productionOrderNumber, "Order", 50);
        OpenedBy = openedBy;
        OpenedAtUtc = now;
        Status = ContainmentStatus.Open;
    }

    public string Number { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
    public string? MaterialCode { get; private set; }
    public string? LotNumber { get; private set; }
    public string? ProductionOrderNumber { get; private set; }
    public ContainmentStatus Status { get; private set; }
    public string OpenedBy { get; private set; } = default!;
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? ClosingNote { get; private set; }

    public IReadOnlyList<ContainmentAction> Actions => actions;

    public ContainmentAction AddAction(ContainmentActionKind kind, string description, string? assignedTo, DateTimeOffset? dueAtUtc)
    {
        if (Status == ContainmentStatus.Closed)
        {
            throw new DomainException($"Case {Number} is closed.");
        }
        var action = new ContainmentAction(Id, kind, description, assignedTo, dueAtUtc);
        actions.Add(action);
        Status = ContainmentStatus.Open;
        return action;
    }

    /// <summary>Moves between Open and Contained when actions are added or completed.</summary>
    public void RefreshStatus(IEnumerable<ContainmentAction> allActions)
    {
        if (Status == ContainmentStatus.Closed)
        {
            return;
        }
        var list = allActions.ToList();
        Status = list.Count > 0 && list.All(action => action.IsDone) ? ContainmentStatus.Contained : ContainmentStatus.Open;
    }

    public void Close(string closer, string note, IEnumerable<ContainmentAction> allActions, DateTimeOffset now)
    {
        if (Status == ContainmentStatus.Closed)
        {
            throw new DomainException($"Case {Number} is already closed.");
        }
        var list = allActions.ToList();
        if (list.Count == 0)
        {
            throw new DomainException("A case needs at least one action before it can be closed.");
        }
        var open = list.Count(action => !action.IsDone);
        if (open > 0)
        {
            throw new DomainException($"{open} action(s) are not done yet.");
        }
        ClosingNote = Guard.Required(note, "Closing note", 1000);
        ClosedBy = closer;
        ClosedAtUtc = now;
        Status = ContainmentStatus.Closed;
    }
}

public class ContainmentAction : TenantEntity
{
    private ContainmentAction() { }

    internal ContainmentAction(Guid caseId, ContainmentActionKind kind, string description, string? assignedTo, DateTimeOffset? dueAtUtc)
    {
        CaseId = caseId;
        Kind = kind;
        Description = Guard.Required(description, "Description", 500);
        AssignedTo = Guard.Optional(assignedTo, "Assigned to", 256);
        DueAtUtc = dueAtUtc;
    }

    public Guid CaseId { get; private set; }
    public ContainmentActionKind Kind { get; private set; }
    public string Description { get; private set; } = default!;
    public string? AssignedTo { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? ResultNote { get; private set; }

    public bool IsDone => CompletedAtUtc is not null;

    public bool IsOverdue(DateTimeOffset now) => !IsDone && DueAtUtc is { } due && due < now;

    public void Complete(string actor, string? resultNote, DateTimeOffset now)
    {
        if (IsDone)
        {
            throw new DomainException("This action is already done.");
        }
        CompletedBy = actor;
        CompletedAtUtc = now;
        ResultNote = Guard.Optional(resultNote, "Result", 500);
    }
}
