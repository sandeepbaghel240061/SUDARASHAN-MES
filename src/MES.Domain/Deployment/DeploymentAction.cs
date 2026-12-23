using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>
/// One thing done with a package on an environment: deploying, redeploying failed items, sending it away, marking it
/// as deployed or rolling a deployment back. The list of actions is the history of what happened where and by whom.
/// </summary>
public class DeploymentAction : TenantEntity
{
    private readonly List<DeploymentItemResult> results = [];

    private DeploymentAction() { }

    public DeploymentAction(
        Guid packageId,
        string projectCode,
        int buildNumber,
        Guid environmentId,
        string environmentCode,
        DeploymentActionType type,
        string optionsJson,
        string requestedBy,
        DateTimeOffset requestedAtUtc,
        DateTimeOffset? scheduledForUtc,
        bool needsApproval)
    {
        DeploymentPackageId = packageId;
        ProjectCode = Guard.Code(projectCode, "Project code");
        BuildNumber = buildNumber;
        EnvironmentId = environmentId;
        EnvironmentCode = Guard.Code(environmentCode, "Environment code");
        Type = type;
        OptionsJson = optionsJson;
        RequestedBy = Guard.Required(requestedBy, "Requested by", 200);
        RequestedAtUtc = requestedAtUtc;
        if (needsApproval)
        {
            ScheduledForUtc = scheduledForUtc;
            Status = DeploymentActionStatus.PendingApproval;
        }
        else
        {
            // Without a chosen time the action is due right away.
            ScheduledForUtc = scheduledForUtc ?? requestedAtUtc;
            Status = DeploymentActionStatus.Scheduled;
        }
    }

    public Guid DeploymentPackageId { get; private set; }
    public string ProjectCode { get; private set; } = default!;
    public int BuildNumber { get; private set; }
    public Guid EnvironmentId { get; private set; }
    public string EnvironmentCode { get; private set; } = default!;
    public DeploymentActionType Type { get; private set; }
    public DeploymentActionStatus Status { get; private set; }
    /// <summary>The deployment options chosen, as JSON.</summary>
    public string OptionsJson { get; private set; } = "{}";
    public string RequestedBy { get; private set; } = default!;
    public DateTimeOffset RequestedAtUtc { get; private set; }
    /// <summary>When the action runs. Set to the request time when no later time was chosen; empty while waiting for approval.</summary>
    public DateTimeOffset? ScheduledForUtc { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public string? ErrorDescription { get; private set; }
    /// <summary>The deployment this rollback undid, or the rollback that undid this deployment.</summary>
    public Guid? RelatedActionId { get; private set; }
    /// <summary>When the primary site was told about this deployment; empty while still to be sent.</summary>
    public DateTimeOffset? PrimaryNotifiedAtUtc { get; private set; }
    public bool PrimaryNotificationNeeded { get; private set; }
    /// <summary>The package id on the other system, for a package that was sent.</summary>
    public string? RemoteReference { get; private set; }

    public IReadOnlyList<DeploymentItemResult> Results => results;

    /// <summary>True when the action is waiting for the moment it should run (after approval and schedule).</summary>
    public bool IsWaiting => Status is DeploymentActionStatus.Scheduled or DeploymentActionStatus.PendingApproval;

    public void Approve(string approver, string? comment, DateTimeOffset now)
    {
        DemandStatus(DeploymentActionStatus.PendingApproval, "approved");
        if (string.Equals(approver, RequestedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who requested the deployment cannot approve it.");
        }
        DecidedBy = Guard.Required(approver, "Approver", 200);
        DecidedAtUtc = now;
        DecisionComment = Guard.Optional(comment, "Comment", 1000);
        ScheduledForUtc ??= now;
        Status = DeploymentActionStatus.Scheduled;
    }

    public void Reject(string approver, string reason, DateTimeOffset now)
    {
        DemandStatus(DeploymentActionStatus.PendingApproval, "rejected");
        DecidedBy = Guard.Required(approver, "Approver", 200);
        DecidedAtUtc = now;
        DecisionComment = Guard.Required(reason, "Reason", 1000);
        Status = DeploymentActionStatus.Rejected;
    }

    public void Cancel(string actor, DateTimeOffset now)
    {
        if (!IsWaiting)
        {
            throw new DomainException($"An action that is {Status} cannot be cancelled.");
        }
        DecidedBy = actor;
        DecidedAtUtc = now;
        Status = DeploymentActionStatus.Cancelled;
    }

    /// <summary>True when the action may run now: approved (or no approval needed) and the scheduled time has come.</summary>
    public bool IsDue(DateTimeOffset now) => Status == DeploymentActionStatus.Scheduled && ScheduledForUtc <= now;

    /// <summary>Records the outcome of running the action. Items that failed make the whole action Failed.</summary>
    public void CompleteWith(IEnumerable<DeploymentItemResult> itemResults, DateTimeOffset now)
    {
        results.Clear();
        results.AddRange(itemResults);
        ProcessedAtUtc = now;
        var failedCount = results.Count(result => result.Outcome == ItemOutcome.Failed);
        Status = failedCount == 0 ? DeploymentActionStatus.Succeeded : DeploymentActionStatus.Failed;
        ErrorDescription = failedCount == 0
            ? null
            : string.Join("; ", results.Where(result => result.Outcome == ItemOutcome.Failed).Take(3).Select(result => $"{result.ItemCode}: {result.Message}"));
    }

    public void CompleteWithoutItems(DateTimeOffset now, string? remoteReference)
    {
        ProcessedAtUtc = now;
        Status = DeploymentActionStatus.Succeeded;
        RemoteReference = Guard.Optional(remoteReference, "Remote reference", 200);
    }

    public void Fail(string errorDescription, DateTimeOffset now)
    {
        ProcessedAtUtc = now;
        Status = DeploymentActionStatus.Failed;
        ErrorDescription = Guard.Optional(errorDescription, "Error", 1000);
    }

    public void MarkRolledBack(Guid rollbackActionId)
    {
        if (Status is not (DeploymentActionStatus.Succeeded or DeploymentActionStatus.Failed))
        {
            throw new DomainException($"A deployment that is {Status} cannot be rolled back.");
        }
        Status = DeploymentActionStatus.RolledBack;
        RelatedActionId = rollbackActionId;
    }

    public void RelateTo(Guid deploymentActionId)
    {
        RelatedActionId = deploymentActionId;
    }

    public void RequirePrimaryNotification()
    {
        PrimaryNotificationNeeded = true;
        PrimaryNotifiedAtUtc = null;
    }

    public void NotePrimaryNotified(DateTimeOffset now)
    {
        PrimaryNotificationNeeded = false;
        PrimaryNotifiedAtUtc = now;
    }

    private void DemandStatus(DeploymentActionStatus expected, string verb)
    {
        if (Status != expected)
        {
            throw new DomainException($"An action that is {Status} cannot be {verb}.");
        }
    }
}

/// <summary>
/// What an action did to one item, with the state of the item before (for rollback). PreviousStateJson is empty when
/// the item did not exist before the deployment.
/// </summary>
public class DeploymentItemResult : Entity
{
    private DeploymentItemResult() { }

    public DeploymentItemResult(DeploymentItemKind kind, string itemCode, ItemOutcome outcome, string message, string? previousStateJson)
    {
        Kind = kind;
        ItemCode = itemCode;
        Outcome = outcome;
        Message = message.Length > 500 ? message[..500] : message;
        PreviousStateJson = previousStateJson;
    }

    public Guid DeploymentActionId { get; private set; }
    public DeploymentItemKind Kind { get; private set; }
    public string ItemCode { get; private set; } = default!;
    public ItemOutcome Outcome { get; private set; }
    public string Message { get; private set; } = default!;
    public string? PreviousStateJson { get; private set; }
}
