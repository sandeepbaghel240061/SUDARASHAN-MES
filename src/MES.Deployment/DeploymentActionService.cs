using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment;

public interface IDeploymentActionService
{
    Task<PagedResult<ActionSummaryDto>> ListAsync(ActionFilter filter, PageRequest page, CancellationToken cancellationToken = default);
    Task<ActionDto> GetAsync(Guid actionId, CancellationToken cancellationToken = default);

    /// <summary>Deploys a package on an environment of this system (now, at a chosen time, or after approval).</summary>
    Task<ActionDto> DeployAsync(DeployRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deploys again only the items that failed (or were skipped) in an earlier deployment.</summary>
    Task<ActionDto> RedeployAsync(Guid actionId, RedeployRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a package to another installation, and optionally has it deployed there.</summary>
    Task<ActionDto> SendAsync(SendRequest request, CancellationToken cancellationToken = default);

    /// <summary>Records that a package is already in place, without changing anything.</summary>
    Task<ActionDto> MarkAsDeployedAsync(MarkDeployedRequest request, CancellationToken cancellationToken = default);

    /// <summary>Puts every item changed by a deployment back to what it was before.</summary>
    Task<ActionDto> RollbackAsync(Guid actionId, RollbackRequest request, CancellationToken cancellationToken = default);

    Task<ActionDto> ApproveAsync(Guid actionId, ApproveActionRequest request, CancellationToken cancellationToken = default);
    Task<ActionDto> RejectAsync(Guid actionId, RejectActionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Cancels an action that is still waiting (scheduled or waiting for approval).</summary>
    Task<ActionDto> CancelAsync(Guid actionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Requests and decisions about deployments: checks the rules (dependencies, newer builds, who may approve), creates
/// the action and runs it when it is due. The actual work is done by the executor.
/// </summary>
internal sealed class DeploymentActionService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IPasswordVerifier passwordVerifier,
    DeploymentExecutor executor,
    DeploymentSite site) : IDeploymentActionService
{
    public async Task<PagedResult<ActionSummaryDto>> ListAsync(ActionFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var actions = db.DeploymentActions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.ProjectCode))
        {
            var projectCode = filter.ProjectCode.Trim().ToUpperInvariant();
            actions = actions.Where(action => action.ProjectCode == projectCode);
        }
        if (!string.IsNullOrWhiteSpace(filter.EnvironmentCode))
        {
            var environmentCode = filter.EnvironmentCode.Trim().ToUpperInvariant();
            actions = actions.Where(action => action.EnvironmentCode == environmentCode);
        }
        if (filter.Status is { } status)
        {
            actions = actions.Where(action => action.Status == status);
        }
        if (filter.Type is { } type)
        {
            actions = actions.Where(action => action.Type == type);
        }
        var totalCount = await actions.CountAsync(cancellationToken);
        var rows = await actions
            .OrderByDescending(action => action.RequestedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(action => new ActionSummaryDto(
                action.Id,
                action.DeploymentPackageId,
                action.ProjectCode,
                action.BuildNumber,
                action.EnvironmentCode,
                action.Type,
                action.Status,
                action.RequestedBy,
                action.RequestedAtUtc,
                action.ScheduledForUtc,
                action.ProcessedAtUtc,
                action.ErrorDescription))
            .ToListAsync(cancellationToken);
        return new PagedResult<ActionSummaryDto>(rows, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<ActionDto> GetAsync(Guid actionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var action = await LoadActionAsync(actionId, tracking: false, cancellationToken);
        return ToDto(action);
    }

    public async Task<ActionDto> DeployAsync(DeployRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var environment = await ResolveEnvironmentAsync(request.EnvironmentCode, cancellationToken);
        RequireLocal(environment);
        var package = await LoadPackageAsync(request.PackageId, cancellationToken);
        await RequireDependenciesAsync(package, environment, request.WithDependencies, cancellationToken);
        await RequireNotOlderThanDeployedAsync(package, environment, request.AllowOlderOverNewer, cancellationToken);
        var options = new DeploymentOptions(
            request.WithDependencies,
            request.OverwriteLocalChanges,
            request.AllowOlderOverNewer,
            false,
            false,
            request.Comment);
        var action = NewAction(package, environment, DeploymentActionType.Deploy, options, request.ScheduledForUtc);
        return await SaveAndRunAsync(action, cancellationToken);
    }

    public async Task<ActionDto> RedeployAsync(Guid actionId, RedeployRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var original = await LoadActionAsync(actionId, tracking: false, cancellationToken);
        var isRepeatable = original.Type is DeploymentActionType.Deploy or DeploymentActionType.Redeploy
            && original.Results.Any(result => result.Outcome is ItemOutcome.Failed or ItemOutcome.Skipped);
        if (!isRepeatable)
        {
            throw new DomainException("Only a deployment with failed or skipped items can be redeployed.");
        }
        var environment = await db.DeploymentEnvironments.FirstAsync(candidate => candidate.Id == original.EnvironmentId, cancellationToken);
        var package = await LoadPackageAsync(original.DeploymentPackageId, cancellationToken);
        var originalOptions = DeploymentExecutor.ReadOptions(original.OptionsJson);
        var options = originalOptions with
        {
            ReprocessSucceededItems = request.ReprocessSucceededItems,
            OverwriteLocalChanges = originalOptions.OverwriteLocalChanges || request.OverwriteLocalChanges,
            WithDependencies = false,
        };
        var action = NewAction(package, environment, DeploymentActionType.Redeploy, options, null);
        action.RelateTo(original.Id);
        return await SaveAndRunAsync(action, cancellationToken);
    }

    public async Task<ActionDto> SendAsync(SendRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var environment = await ResolveEnvironmentAsync(request.EnvironmentCode, cancellationToken);
        if (environment.IsLocal)
        {
            throw new DomainException("This is your own system. Deploy the package here instead of sending it.");
        }
        var package = await LoadPackageAsync(request.PackageId, cancellationToken);
        var options = new DeploymentOptions(false, false, false, false, request.DeployAfterSend, null);
        var action = new DeploymentAction(
            package.Id,
            package.ProjectCode,
            package.BuildNumber,
            environment.Id,
            environment.Code,
            DeploymentActionType.Send,
            DeploymentExecutor.WriteOptions(options),
            guard.ActorName,
            clock.UtcNow,
            null,
            needsApproval: false);
        return await SaveAndRunAsync(action, cancellationToken);
    }

    public async Task<ActionDto> MarkAsDeployedAsync(MarkDeployedRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var reason = Guard.Required(request.Reason, "Reason", 1000);
        var environment = await ResolveEnvironmentAsync(request.EnvironmentCode, cancellationToken);
        var package = await LoadPackageAsync(request.PackageId, cancellationToken);
        if (await executor.IsBuildInPlaceAsync(environment.Id, package.ProjectCode, package.BuildNumber, cancellationToken))
        {
            throw new DomainException("This package is already deployed (or marked as deployed) on that environment.");
        }
        var options = new DeploymentOptions(false, false, true, false, false, reason);
        var action = NewAction(package, environment, DeploymentActionType.MarkAsDeployed, options, null);
        return await SaveAndRunAsync(action, cancellationToken);
    }

    public async Task<ActionDto> RollbackAsync(Guid actionId, RollbackRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var reason = Guard.Required(request.Reason, "Reason", 1000);
        var original = await LoadActionAsync(actionId, tracking: false, cancellationToken);
        if (original.Type is not (DeploymentActionType.Deploy or DeploymentActionType.Redeploy)
            || original.Status is not (DeploymentActionStatus.Succeeded or DeploymentActionStatus.Failed))
        {
            throw new DomainException("Only a finished deployment can be rolled back.");
        }
        if (!original.Results.Any(result => result.Outcome is ItemOutcome.Created or ItemOutcome.Updated))
        {
            throw new DomainException("This deployment changed nothing, so there is nothing to roll back.");
        }
        var environment = await db.DeploymentEnvironments.FirstAsync(candidate => candidate.Id == original.EnvironmentId, cancellationToken);
        RequireLocal(environment);
        var laterDeploymentExists = await db.DeploymentActions.AsNoTracking().AnyAsync(
            candidate => candidate.EnvironmentId == original.EnvironmentId
                && candidate.ProjectCode == original.ProjectCode
                && candidate.Id != original.Id
                && candidate.ProcessedAtUtc > original.ProcessedAtUtc
                && candidate.Status == DeploymentActionStatus.Succeeded
                && (candidate.Type == DeploymentActionType.Deploy || candidate.Type == DeploymentActionType.Redeploy),
            cancellationToken);
        if (laterDeploymentExists)
        {
            throw new DomainException("A later deployment of this project exists on the environment. Roll that one back first.");
        }
        var package = await LoadPackageAsync(original.DeploymentPackageId, cancellationToken);
        var options = new DeploymentOptions(false, false, true, false, false, reason);
        var action = NewAction(package, environment, DeploymentActionType.Rollback, options, null);
        action.RelateTo(original.Id);
        return await SaveAndRunAsync(action, cancellationToken);
    }

    public async Task<ActionDto> ApproveAsync(Guid actionId, ApproveActionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Approve, cancellationToken);
        await DemandPasswordAsync(request.Password, cancellationToken);
        var action = await LoadActionAsync(actionId, tracking: true, cancellationToken);
        action.Approve(guard.ActorName, request.Comment, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(DeploymentAction), action.Id.ToString(), $"Approved {action.Type} of {action.ProjectCode} build {action.BuildNumber} on {action.EnvironmentCode}");
        await db.SaveChangesAsync(cancellationToken);
        return await RunIfDueAsync(action, cancellationToken);
    }

    public async Task<ActionDto> RejectAsync(Guid actionId, RejectActionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Approve, cancellationToken);
        await DemandPasswordAsync(request.Password, cancellationToken);
        var action = await LoadActionAsync(actionId, tracking: true, cancellationToken);
        action.Reject(guard.ActorName, request.Reason, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(DeploymentAction), action.Id.ToString(), $"Rejected {action.Type} of {action.ProjectCode} build {action.BuildNumber} on {action.EnvironmentCode}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(action);
    }

    public async Task<ActionDto> CancelAsync(Guid actionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var action = await LoadActionAsync(actionId, tracking: true, cancellationToken);
        action.Cancel(guard.ActorName, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(DeploymentAction), action.Id.ToString(), $"Cancelled {action.Type} of {action.ProjectCode} build {action.BuildNumber} on {action.EnvironmentCode}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(action);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private DeploymentAction NewAction(
        DeploymentPackage package,
        DeploymentEnvironment environment,
        DeploymentActionType type,
        DeploymentOptions options,
        DateTimeOffset? scheduledForUtc)
    {
        var now = clock.UtcNow;
        var runLater = scheduledForUtc is { } scheduledTime && scheduledTime > now;
        return new DeploymentAction(
            package.Id,
            package.ProjectCode,
            package.BuildNumber,
            environment.Id,
            environment.Code,
            type,
            DeploymentExecutor.WriteOptions(options),
            guard.ActorName,
            now,
            runLater ? scheduledForUtc : null,
            environment.RequiresApproval);
    }

    private async Task<ActionDto> SaveAndRunAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        db.DeploymentActions.Add(action);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(DeploymentAction),
            action.Id.ToString(),
            $"Requested {action.Type} of {action.ProjectCode} build {action.BuildNumber} on {action.EnvironmentCode} ({action.Status})");
        await db.SaveChangesAsync(cancellationToken);
        return await RunIfDueAsync(action, cancellationToken);
    }

    private async Task<ActionDto> RunIfDueAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        if (action.IsDue(clock.UtcNow))
        {
            await executor.RunAsync(action, cancellationToken);
        }
        return ToDto(action);
    }

    private async Task DemandPasswordAsync(string? password, CancellationToken cancellationToken)
    {
        if (!await passwordVerifier.VerifyCurrentUserAsync(password, cancellationToken))
        {
            throw new ValidationFailedException("password", "The password is not correct. Nothing was changed.");
        }
    }

    private async Task<DeploymentEnvironment> ResolveEnvironmentAsync(string environmentCode, CancellationToken cancellationToken)
    {
        DeploymentEnvironment environment;
        if (string.Equals(environmentCode, HttpPackageTransport.LocalEnvironmentAlias, StringComparison.OrdinalIgnoreCase))
        {
            environment = await site.LocalEnvironmentAsync(cancellationToken);
        }
        else
        {
            var code = Guard.Code(environmentCode, "Environment");
            environment = await db.DeploymentEnvironments.FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken)
                ?? throw new NotFoundException(nameof(DeploymentEnvironment), code);
        }
        if (!environment.IsActive)
        {
            throw new DomainException($"Environment {environment.Code} is switched off.");
        }
        return environment;
    }

    private static void RequireLocal(DeploymentEnvironment environment)
    {
        if (!environment.IsLocal)
        {
            throw new DomainException($"{environment.Code} is another system. Send the package there; that system deploys it.");
        }
    }

    private async Task RequireDependenciesAsync(
        DeploymentPackage package,
        DeploymentEnvironment environment,
        bool withDependencies,
        CancellationToken cancellationToken)
    {
        if (withDependencies)
        {
            return;
        }
        var missing = new List<string>();
        foreach (var dependency in package.Dependencies)
        {
            if (!await executor.IsBuildInPlaceAsync(environment.Id, dependency.RequiredProjectCode, dependency.RequiredBuildNumber, cancellationToken))
            {
                missing.Add($"{dependency.RequiredProjectCode} build {dependency.RequiredBuildNumber}");
            }
        }
        if (missing.Count > 0)
        {
            throw new DomainException(
                $"These packages must be deployed on {environment.Code} first: {string.Join(", ", missing)}. Choose 'with dependencies' to deploy them in order.");
        }
    }

    private async Task RequireNotOlderThanDeployedAsync(
        DeploymentPackage package,
        DeploymentEnvironment environment,
        bool allowOlderOverNewer,
        CancellationToken cancellationToken)
    {
        var deployedBuild = await db.EnvironmentBuilds.AsNoTracking()
            .Where(build => build.EnvironmentId == environment.Id && build.ProjectCode == package.ProjectCode)
            .Select(build => (int?)build.BuildNumber)
            .FirstOrDefaultAsync(cancellationToken);
        if (deployedBuild is { } buildInPlace && buildInPlace > package.BuildNumber && !allowOlderOverNewer)
        {
            throw new DomainException(
                $"{environment.Code} already has build {buildInPlace} of {package.ProjectCode}; this is build {package.BuildNumber}. Choose 'allow older over newer' if that is intended.");
        }
    }

    private async Task<DeploymentPackage> LoadPackageAsync(Guid packageId, CancellationToken cancellationToken)
    {
        return await db.DeploymentPackages.AsNoTracking()
            .Include(package => package.Dependencies)
            .FirstOrDefaultAsync(package => package.Id == packageId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentPackage), packageId);
    }

    private async Task<DeploymentAction> LoadActionAsync(Guid actionId, bool tracking, CancellationToken cancellationToken)
    {
        var query = tracking ? db.DeploymentActions.AsQueryable() : db.DeploymentActions.AsNoTracking();
        return await query.Include(action => action.Results).FirstOrDefaultAsync(action => action.Id == actionId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentAction), actionId);
    }

    internal static ActionDto ToDto(DeploymentAction action)
    {
        return new ActionDto(
            action.Id,
            action.DeploymentPackageId,
            action.ProjectCode,
            action.BuildNumber,
            action.EnvironmentCode,
            action.Type,
            action.Status,
            DeploymentExecutor.ReadOptions(action.OptionsJson),
            action.RequestedBy,
            action.RequestedAtUtc,
            action.ScheduledForUtc,
            action.DecidedBy,
            action.DecidedAtUtc,
            action.DecisionComment,
            action.ProcessedAtUtc,
            action.ErrorDescription,
            action.RelatedActionId,
            action.RemoteReference,
            action.Results.Select(result => new ActionItemResultDto(result.Kind, result.ItemCode, result.Outcome, result.Message)).ToList());
    }
}
