using MES.Domain.Common;

namespace MES.Domain.Quality;

/// <summary>The 8D description of a CAPA (D1, D2, D3, D4 summary, D7).</summary>
public sealed record EightDisciplinesData(
    string? TeamMembers,
    string? ProblemStatement,
    string? ContainmentSummary,
    string? RootCauseSummary,
    string? PreventRecurrence);

/// <summary>
/// Corrective and preventive action (CAPA), worked through the eight disciplines (8D):
/// D1 team, D2 problem description, D3 containment, D4 root cause, D5 chosen corrective actions, D6 implementation,
/// D7 prevention of recurrence, D8 closure after an effectiveness check.
/// <para>
/// Status: Investigation → ActionsInProgress (problem described and a root cause confirmed) → AwaitingVerification
/// (every corrective or preventive action done) → Closed (effectiveness verified by someone other than the owner).
/// A verification that finds the actions not effective sends the CAPA back to ActionsInProgress.
/// </para>
/// </summary>
public class CorrectiveAction : TenantEntity
{
    private readonly List<CapaAction> _actions = [];
    private readonly List<RootCause> _rootCauses = [];

    private CorrectiveAction() { }

    public CorrectiveAction(
        string number,
        CorrectiveActionType type,
        string title,
        string? source,
        Guid? plantId,
        string owner,
        DateOnly? dueDate,
        DateTimeOffset now,
        string actor)
    {
        Number = Guard.Code(number, "CAPA number");
        Type = type;
        Title = Guard.Required(title, "Title");
        Source = Guard.Optional(source, "Source", 500);
        PlantId = plantId;
        Owner = Guard.Required(owner, "Owner", 256);
        DueDate = dueDate;
        Status = CorrectiveActionStatus.Investigation;
        OpenedAtUtc = now;
        OpenedBy = actor;
    }

    public string Number { get; private set; } = default!;
    public CorrectiveActionType Type { get; private set; }
    public string Title { get; private set; } = default!;
    /// <summary>What started the CAPA (customer complaint, audit finding, trend ...). Linked nonconformances point here.</summary>
    public string? Source { get; private set; }
    public Guid? PlantId { get; private set; }
    /// <summary>User name of the person responsible. That person cannot verify the effectiveness.</summary>
    public string Owner { get; private set; } = default!;
    public DateOnly? DueDate { get; private set; }
    public CorrectiveActionStatus Status { get; private set; }
    public DateTimeOffset OpenedAtUtc { get; private set; }
    public string OpenedBy { get; private set; } = default!;
    /// <summary>D1.</summary>
    public string? TeamMembers { get; private set; }
    /// <summary>D2: what, where, when, how many (is / is not).</summary>
    public string? ProblemStatement { get; private set; }
    /// <summary>D3.</summary>
    public string? ContainmentSummary { get; private set; }
    /// <summary>D4 summary; the analysed causes are in <see cref="RootCauses"/>.</summary>
    public string? RootCauseSummary { get; private set; }
    /// <summary>D7: standards, FMEA, control plans and work instructions updated.</summary>
    public string? PreventRecurrence { get; private set; }
    /// <summary>D8: evidence of the effectiveness check.</summary>
    public string? EffectivenessEvidence { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public string? CancelReason { get; private set; }
    public IReadOnlyCollection<CapaAction> Actions => _actions;
    public IReadOnlyCollection<RootCause> RootCauses => _rootCauses;

    public bool IsFinished => Status is CorrectiveActionStatus.Closed or CorrectiveActionStatus.Cancelled;

    public bool IsOverdue(DateOnly today)
    {
        return !IsFinished && DueDate is { } dueDate && dueDate < today;
    }

    public void UpdateHeader(string title, string? source, string owner, DateOnly? dueDate)
    {
        EnsureOpen();
        Title = Guard.Required(title, "Title");
        Source = Guard.Optional(source, "Source", 500);
        Owner = Guard.Required(owner, "Owner", 256);
        DueDate = dueDate;
    }

    public void UpdateEightDisciplines(EightDisciplinesData data)
    {
        EnsureOpen();
        TeamMembers = Guard.Optional(data.TeamMembers, "Team members", 1000);
        ProblemStatement = Guard.Optional(data.ProblemStatement, "Problem statement", 4000);
        ContainmentSummary = Guard.Optional(data.ContainmentSummary, "Containment", 2000);
        RootCauseSummary = Guard.Optional(data.RootCauseSummary, "Root cause summary", 2000);
        PreventRecurrence = Guard.Optional(data.PreventRecurrence, "Prevent recurrence", 2000);
    }

    public RootCause AddRootCause(
        RootCauseMethod method,
        CauseCategory? category,
        string description,
        string? whyChain,
        bool isConfirmed)
    {
        EnsureOpen();
        var rootCause = new RootCause(Id, method, category, description, whyChain, isConfirmed);
        _rootCauses.Add(rootCause);
        return rootCause;
    }

    public void SetRootCauseConfirmed(Guid rootCauseId, bool isConfirmed)
    {
        EnsureOpen();
        GetRootCause(rootCauseId).SetConfirmed(isConfirmed);
    }

    public void RemoveRootCause(Guid rootCauseId)
    {
        if (Status != CorrectiveActionStatus.Investigation)
        {
            throw new DomainException("Root causes can only be removed during the investigation.");
        }
        _rootCauses.Remove(GetRootCause(rootCauseId));
    }

    public CapaAction AddAction(
        CapaActionType type,
        string description,
        string responsible,
        DateOnly? dueDate)
    {
        EnsureOpen();
        if (Status == CorrectiveActionStatus.AwaitingVerification && type != CapaActionType.Containment)
        {
            throw new DomainException("The CAPA is awaiting verification; record the result of the check first.");
        }
        var action = new CapaAction(Id, type, description, responsible, dueDate);
        _actions.Add(action);
        return action;
    }

    public void CompleteAction(Guid actionId, string? result, DateTimeOffset now, string actor)
    {
        EnsureOpen();
        GetAction(actionId).Complete(result, now, actor);
    }

    public void CancelAction(Guid actionId, string? reason, DateTimeOffset now, string actor)
    {
        EnsureOpen();
        GetAction(actionId).Cancel(reason, now, actor);
    }

    /// <summary>D4 → D5: the problem is described and at least one root cause is confirmed.</summary>
    public void StartActions()
    {
        if (Status != CorrectiveActionStatus.Investigation)
        {
            throw new DomainException($"CAPA {Number} is {Status}.");
        }
        if (string.IsNullOrWhiteSpace(ProblemStatement))
        {
            throw new DomainException("Describe the problem (D2) before choosing actions.");
        }
        var hasConfirmedCause = _rootCauses.Any(rootCause => rootCause.IsConfirmed);
        if (!hasConfirmedCause)
        {
            throw new DomainException(
                Type == CorrectiveActionType.Corrective
                    ? "Confirm at least one root cause (D4) before choosing corrective actions."
                    : "Confirm at least one potential cause before choosing preventive actions.");
        }
        Status = CorrectiveActionStatus.ActionsInProgress;
    }

    /// <summary>D6 → D7/D8: every corrective and preventive action is completed or cancelled, at least one completed.</summary>
    public void RequestVerification()
    {
        if (Status != CorrectiveActionStatus.ActionsInProgress)
        {
            throw new DomainException($"CAPA {Number} is {Status}; actions are not in progress.");
        }
        var permanentActions = _actions
            .Where(action => action.Type is CapaActionType.Corrective or CapaActionType.Preventive)
            .ToList();
        if (!permanentActions.Any(action => action.Status == CapaActionStatus.Completed))
        {
            throw new DomainException("Complete at least one corrective or preventive action first.");
        }
        var openActions = _actions.Where(action => action.Status == CapaActionStatus.Open).ToList();
        if (openActions.Count > 0)
        {
            throw new DomainException(
                $"{openActions.Count} action(s) are still open: {string.Join("; ", openActions.Select(action => action.Description))}.");
        }
        Status = CorrectiveActionStatus.AwaitingVerification;
    }

    /// <summary>
    /// D8: the effectiveness check by a person other than the owner. Effective closes the CAPA; not effective
    /// sends it back to the actions.
    /// </summary>
    public void Verify(bool isEffective, string? evidence, DateTimeOffset now, string actor)
    {
        if (Status != CorrectiveActionStatus.AwaitingVerification)
        {
            throw new DomainException($"CAPA {Number} is {Status}; it is not awaiting verification.");
        }
        if (string.Equals(actor, Owner, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"{Owner} owns CAPA {Number}; another person must verify its effectiveness (segregation of duties).");
        }
        var checkedEvidence = Guard.Required(evidence, "Evidence of the effectiveness check", 2000);
        var stamp = $"{now:yyyy-MM-dd} {actor}: {(isEffective ? "effective" : "not effective")} – {checkedEvidence}";
        if (string.IsNullOrEmpty(EffectivenessEvidence))
        {
            EffectivenessEvidence = stamp;
        }
        else
        {
            EffectivenessEvidence = Guard.Optional(EffectivenessEvidence + "\n" + stamp, "Evidence", 4000);
        }
        if (isEffective)
        {
            VerifiedBy = actor;
            VerifiedAtUtc = now;
            ClosedAtUtc = now;
            Status = CorrectiveActionStatus.Closed;
        }
        else
        {
            Status = CorrectiveActionStatus.ActionsInProgress;
        }
    }

    public void Cancel(string? reason, DateTimeOffset now)
    {
        EnsureOpen();
        CancelReason = Guard.Required(reason, "Reason", 1000);
        ClosedAtUtc = now;
        Status = CorrectiveActionStatus.Cancelled;
    }

    private CapaAction GetAction(Guid actionId)
    {
        var action = _actions.FirstOrDefault(existing => existing.Id == actionId);
        if (action is null)
        {
            throw new DomainException("Action not found in this CAPA.");
        }
        return action;
    }

    private RootCause GetRootCause(Guid rootCauseId)
    {
        var rootCause = _rootCauses.FirstOrDefault(existing => existing.Id == rootCauseId);
        if (rootCause is null)
        {
            throw new DomainException("Root cause not found in this CAPA.");
        }
        return rootCause;
    }

    private void EnsureOpen()
    {
        if (IsFinished)
        {
            throw new DomainException($"CAPA {Number} is {Status}.");
        }
    }
}

/// <summary>An action of a CAPA: containment (D3), corrective (D5/D6) or preventive (D7).</summary>
public class CapaAction : Entity
{
    private CapaAction() { }

    internal CapaAction(Guid correctiveActionId, CapaActionType type, string description, string responsible, DateOnly? dueDate)
    {
        CorrectiveActionId = correctiveActionId;
        Type = type;
        Description = Guard.Required(description, "Action", 1000);
        Responsible = Guard.Required(responsible, "Responsible", 256);
        DueDate = dueDate;
        Status = CapaActionStatus.Open;
    }

    public Guid CorrectiveActionId { get; private set; }
    public CapaActionType Type { get; private set; }
    public string Description { get; private set; } = default!;
    public string Responsible { get; private set; } = default!;
    public DateOnly? DueDate { get; private set; }
    public CapaActionStatus Status { get; private set; }
    public string? Result { get; private set; }
    public string? CompletedBy { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    internal void Complete(string? result, DateTimeOffset now, string actor)
    {
        if (Status != CapaActionStatus.Open)
        {
            throw new DomainException($"The action is already {Status}.");
        }
        Result = Guard.Required(result, "Result", 1000);
        CompletedBy = actor;
        CompletedAtUtc = now;
        Status = CapaActionStatus.Completed;
    }

    internal void Cancel(string? reason, DateTimeOffset now, string actor)
    {
        if (Status != CapaActionStatus.Open)
        {
            throw new DomainException($"The action is already {Status}.");
        }
        Result = Guard.Required(reason, "Reason", 1000);
        CompletedBy = actor;
        CompletedAtUtc = now;
        Status = CapaActionStatus.Cancelled;
    }
}

/// <summary>A cause found in the root-cause analysis (D4), for example one branch of a 5-Why chain or an Ishikawa bone.</summary>
public class RootCause : Entity
{
    private RootCause() { }

    internal RootCause(
        Guid correctiveActionId,
        RootCauseMethod method,
        CauseCategory? category,
        string description,
        string? whyChain,
        bool isConfirmed)
    {
        CorrectiveActionId = correctiveActionId;
        Method = method;
        Category = category;
        Description = Guard.Required(description, "Cause", 1000);
        WhyChain = Guard.Optional(whyChain, "Why chain", 2000);
        IsConfirmed = isConfirmed;
    }

    public Guid CorrectiveActionId { get; private set; }
    public RootCauseMethod Method { get; private set; }
    public CauseCategory? Category { get; private set; }
    public string Description { get; private set; } = default!;
    /// <summary>For 5-Why: one "why" per line, from the symptom down to the root cause.</summary>
    public string? WhyChain { get; private set; }
    /// <summary>Verified (for example by turning the cause on and off), not only suspected.</summary>
    public bool IsConfirmed { get; private set; }

    internal void SetConfirmed(bool isConfirmed)
    {
        IsConfirmed = isConfirmed;
    }
}
