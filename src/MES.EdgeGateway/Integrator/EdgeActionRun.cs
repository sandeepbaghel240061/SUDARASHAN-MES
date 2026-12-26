using MES.Domain.Machines;

namespace MES.EdgeGateway.Integrator;

/// <summary>
/// One queued or finished run of an action, as the Machine Integrator client keeps it in its local database. It holds
/// everything needed to run the action later (the parameters and the point values of the trigger), so a change of the
/// configuration or a restart does not affect a run that is already queued.
/// </summary>
public sealed class EdgeActionRun
{
    public Guid RunId { get; set; } = Guid.CreateVersion7();
    public Guid GroupId { get; set; }
    public Guid ActionId { get; set; }
    public string GroupCode { get; set; } = "";
    public string ActionCode { get; set; } = "";
    public int Sequence { get; set; }
    public ActionType Type { get; set; }
    public string ParametersJson { get; set; } = "{}";
    public ActionTrigger Trigger { get; set; }
    public Guid? TriggerTagId { get; set; }
    public string? QueueName { get; set; }
    public bool IsPersistent { get; set; }
    public int MaximumAttempts { get; set; } = 1;
    public int RetryDelaySeconds { get; set; }
    public string SnapshotJson { get; set; } = "[]";
    public ActionExecutionStatus Status { get; set; } = ActionExecutionStatus.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset NextAttemptAtUtc { get; set; }
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? Error { get; set; }
    public string? Result { get; set; }
    /// <summary>True once the MES confirmed it received the report of this finished run.</summary>
    public bool IsReported { get; set; }

    public bool IsFinished =>
        Status is ActionExecutionStatus.Succeeded or ActionExecutionStatus.Failed or ActionExecutionStatus.Abandoned;

    /// <summary>Actions that need the MES (the process engine, Andon) instead of the machines.</summary>
    public bool NeedsServer => Type is ActionType.InvokeProcess or ActionType.RaiseAndon;

    public void Start(DateTimeOffset atUtc)
    {
        Status = ActionExecutionStatus.Running;
        Attempts = Attempts + 1;
        StartedAtUtc = atUtc;
    }

    public void Succeed(DateTimeOffset atUtc, string? result)
    {
        Status = ActionExecutionStatus.Succeeded;
        CompletedAtUtc = atUtc;
        Error = null;
        Result = Truncate(result, 500);
    }

    /// <summary>Records a failed attempt. The run is tried again later unless all attempts were used.</summary>
    public void Fail(DateTimeOffset atUtc, string error)
    {
        Error = Truncate(error, 1000);
        if (Attempts >= MaximumAttempts)
        {
            Status = ActionExecutionStatus.Failed;
            CompletedAtUtc = atUtc;
            return;
        }
        Status = ActionExecutionStatus.Pending;
        NextAttemptAtUtc = atUtc.AddSeconds(RetryDelaySeconds);
    }

    public void Abandon(DateTimeOffset atUtc, string reason)
    {
        Status = ActionExecutionStatus.Abandoned;
        CompletedAtUtc = atUtc;
        Error = Truncate(reason, 1000);
    }

    /// <summary>Back in the queue without using an attempt (a request to the MES that did not get through).</summary>
    public void ReturnToQueue(DateTimeOffset atUtc)
    {
        Status = ActionExecutionStatus.Pending;
        Attempts = Math.Max(0, Attempts - 1);
        NextAttemptAtUtc = atUtc;
    }

    private static string? Truncate(string? text, int maximumLength)
    {
        if (text is null || text.Length <= maximumLength)
        {
            return text;
        }
        return text[..maximumLength];
    }
}
