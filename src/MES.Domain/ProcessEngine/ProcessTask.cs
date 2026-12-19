using System.Text.RegularExpressions;
using MES.Domain.Common;

namespace MES.Domain.ProcessEngine;

/// <summary>Values of a new process task, set by the activity that waits.</summary>
public sealed record ProcessTaskData(
    ProcessTaskKind Kind,
    string Title,
    string? Instructions,
    string? AssignedRole,
    string? InputVariable,
    string? InputPattern,
    DateTimeOffset? DueAtUtc,
    DateTimeOffset? EscalateAtUtc,
    string? EscalationRole,
    string? EventName,
    string? CorrelationKey,
    Guid? ChildInstanceId,
    bool StarterMayNotComplete);

/// <summary>
/// Something an instance waits for: a person's approval or input (scan, badge, value), a timer, a named event or a
/// subprocess. Approvals and inputs appear in the task list of the users of <see cref="AssignedRole"/>; overdue
/// ones are escalated to <see cref="EscalationRole"/>. Completing the task resumes the instance.
/// </summary>
public class ProcessTask : TenantEntity
{
    private ProcessTask() { }

    public ProcessTask(Guid processInstanceId, string instanceNumber, string nodeId, string tokenId, ProcessTaskData data, string startedBy)
    {
        ProcessInstanceId = processInstanceId;
        InstanceNumber = instanceNumber;
        NodeId = nodeId;
        TokenId = tokenId;
        Kind = data.Kind;
        Title = Guard.Required(data.Title, "Title", 200);
        Instructions = Guard.Optional(data.Instructions, "Instructions", 2000);
        AssignedRole = Guard.Optional(data.AssignedRole, "Role", 100);
        InputVariable = Guard.Optional(data.InputVariable, "Input variable", 100);
        InputPattern = Guard.Optional(data.InputPattern, "Input pattern", 500);
        DueAtUtc = data.DueAtUtc;
        EscalateAtUtc = data.EscalateAtUtc;
        EscalationRole = Guard.Optional(data.EscalationRole, "Escalation role", 100);
        EventName = Guard.Optional(data.EventName, "Event name", 100)?.ToLowerInvariant();
        CorrelationKey = Guard.Optional(data.CorrelationKey, "Correlation key", 200);
        ChildInstanceId = data.ChildInstanceId;
        InstanceStartedBy = startedBy;
        StarterMayNotComplete = data.StarterMayNotComplete;
        Status = ProcessTaskStatus.Open;
        if (IsForPeople && AssignedRole is null)
        {
            throw new DomainException("A task for people needs a role.");
        }
        if (Kind == ProcessTaskKind.Timer && DueAtUtc is null)
        {
            throw new DomainException("A timer needs a due time.");
        }
        if (Kind == ProcessTaskKind.Event && EventName is null)
        {
            throw new DomainException("Waiting for an event needs the event name.");
        }
    }

    public Guid ProcessInstanceId { get; private set; }
    public string InstanceNumber { get; private set; } = default!;
    public string NodeId { get; private set; } = default!;
    public string TokenId { get; private set; } = default!;
    public ProcessTaskKind Kind { get; private set; }
    public ProcessTaskStatus Status { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Instructions { get; private set; }
    public string? AssignedRole { get; private set; }
    /// <summary>For inputs: the variable that receives the value.</summary>
    public string? InputVariable { get; private set; }
    /// <summary>For inputs: a regular expression the whole value must match.</summary>
    public string? InputPattern { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public DateTimeOffset? EscalateAtUtc { get; private set; }
    public string? EscalationRole { get; private set; }
    public DateTimeOffset? EscalatedAtUtc { get; private set; }
    public string? EventName { get; private set; }
    public string? CorrelationKey { get; private set; }
    public Guid? ChildInstanceId { get; private set; }
    public string InstanceStartedBy { get; private set; } = default!;
    /// <summary>Segregation of duties: the person who started the instance cannot approve it.</summary>
    public bool StarterMayNotComplete { get; private set; }
    public string? Outcome { get; private set; }
    public string? ResultValue { get; private set; }
    public string? Comment { get; private set; }
    public string? CompletedBy { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public bool IsForPeople => Kind is ProcessTaskKind.Approval or ProcessTaskKind.Input;

    public bool IsOverdue(DateTimeOffset now) => Status == ProcessTaskStatus.Open && DueAtUtc is { } due && due < now && IsForPeople;

    /// <summary>A person approves or rejects. A rejection needs a comment.</summary>
    public void Decide(bool approve, string? comment, DateTimeOffset now, string actor)
    {
        EnsureOpen(ProcessTaskKind.Approval);
        EnsureActorMayComplete(actor);
        if (!approve && string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A rejection needs a comment.");
        }
        Complete(approve ? "approved" : "rejected", null, comment, now, actor);
    }

    /// <summary>A person enters or scans the value. It must match the pattern, if there is one.</summary>
    public void SubmitInput(string? value, string? comment, DateTimeOffset now, string actor)
    {
        EnsureOpen(ProcessTaskKind.Input);
        EnsureActorMayComplete(actor);
        var trimmed = Guard.Required(value, "Value", 2000);
        if (InputPattern is not null && !MatchesPattern(trimmed, InputPattern))
        {
            throw new DomainException($"'{trimmed}' does not have the expected format.");
        }
        Complete("entered", trimmed, comment, now, actor);
    }

    /// <summary>A timer is due, an event arrived or a subprocess finished.</summary>
    public void CompleteBySystem(string outcome, string? resultValue, DateTimeOffset now, string actor)
    {
        if (Status != ProcessTaskStatus.Open)
        {
            throw new DomainException($"Task '{Title}' is {Status}.");
        }
        if (IsForPeople)
        {
            throw new DomainException($"Task '{Title}' must be completed by a person.");
        }
        Complete(outcome, resultValue, null, now, actor);
    }

    public void Cancel(DateTimeOffset now, string actor)
    {
        if (Status != ProcessTaskStatus.Open)
        {
            return;
        }
        Status = ProcessTaskStatus.Cancelled;
        CompletedAtUtc = now;
        CompletedBy = actor;
    }

    public void MarkEscalated(DateTimeOffset now)
    {
        EscalatedAtUtc = now;
    }

    public static bool MatchesPattern(string value, string pattern)
    {
        try
        {
            return Regex.IsMatch(value, $"^(?:{pattern})$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException)
        {
            throw new DomainException($"The input pattern '{pattern}' is not a valid regular expression.");
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    private void EnsureOpen(ProcessTaskKind expectedKind)
    {
        if (Status != ProcessTaskStatus.Open)
        {
            throw new DomainException($"Task '{Title}' is already {Status}.");
        }
        if (Kind != expectedKind)
        {
            throw new DomainException($"Task '{Title}' is a {Kind} task, not a {expectedKind} task.");
        }
    }

    private void EnsureActorMayComplete(string actor)
    {
        if (StarterMayNotComplete && string.Equals(InstanceStartedBy, actor, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who started the process cannot complete this task.");
        }
    }

    private void Complete(string outcome, string? resultValue, string? comment, DateTimeOffset now, string actor)
    {
        Outcome = outcome;
        ResultValue = resultValue;
        Comment = Guard.Optional(comment, "Comment", 2000);
        CompletedBy = actor;
        CompletedAtUtc = now;
        Status = ProcessTaskStatus.Completed;
    }
}
