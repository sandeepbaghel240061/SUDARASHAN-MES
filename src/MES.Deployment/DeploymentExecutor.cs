using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

/// <summary>
/// Carries out a deployment action that is due: puts the items of the package (and, if asked, the packages it
/// depends on) in place one by one, keeps the state before each change for rollback, remembers which content was
/// deployed so later local changes are noticed, records the build on the environment and tells the primary site.
/// Used by the request handlers and by the background run of scheduled actions.
/// </summary>
internal sealed class DeploymentExecutor(
    IApplicationDbContext db,
    ItemHandlers handlers,
    IPackageTransport transport,
    DeploymentSite site,
    IAuditTrail audit,
    IClock clock,
    IOptions<DeploymentSettings> settings)
{
    private static readonly JsonSerializerOptions OptionsSerializer = new(JsonSerializerDefaults.Web);

    public static string WriteOptions(DeploymentOptions options) => JsonSerializer.Serialize(options, OptionsSerializer);

    public static DeploymentOptions ReadOptions(string optionsJson)
    {
        return JsonSerializer.Deserialize<DeploymentOptions>(optionsJson, OptionsSerializer)
            ?? new DeploymentOptions(false, false, false, false, false, null);
    }

    /// <summary>Runs the action now. Never throws for item problems; they are recorded as results.</summary>
    public async Task RunAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        try
        {
            switch (action.Type)
            {
                case DeploymentActionType.Deploy:
                case DeploymentActionType.Redeploy:
                    await RunDeployAsync(action, cancellationToken);
                    break;
                case DeploymentActionType.Rollback:
                    await RunRollbackAsync(action, cancellationToken);
                    break;
                case DeploymentActionType.MarkAsDeployed:
                    await RunMarkAsDeployedAsync(action, cancellationToken);
                    break;
                case DeploymentActionType.Send:
                    await RunSendAsync(action, cancellationToken);
                    break;
                default:
                    throw new DomainException($"Action type {action.Type} cannot be run.");
            }
        }
        catch (DomainException exception)
        {
            action.Fail(exception.Message, clock.UtcNow);
        }
        catch (DeploymentTransportException exception)
        {
            action.Fail(exception.Message, clock.UtcNow);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(DeploymentAction),
            action.Id.ToString(),
            $"{action.Type} of {action.ProjectCode} build {action.BuildNumber} on {action.EnvironmentCode}: {action.Status}");
        await db.SaveChangesAsync(cancellationToken);
        if (action.Status == DeploymentActionStatus.Succeeded && action.PrimaryNotificationNeeded)
        {
            await TryNotifyPrimaryAsync(action, cancellationToken);
        }
    }

    /// <summary>Sends the notification for a deployment to the primary site. A failure is kept for a later retry.</summary>
    public async Task TryNotifyPrimaryAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var primary = await db.DeploymentEnvironments.AsNoTracking()
            .FirstOrDefaultAsync(environment => environment.IsPrimary && !environment.IsLocal && environment.IsActive, cancellationToken);
        if (primary is null)
        {
            action.NotePrimaryNotified(clock.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            return;
        }
        var localEnvironment = await site.LocalEnvironmentAsync(cancellationToken);
        var notification = new DeploymentNotificationRequest(
            localEnvironment.Code,
            action.ProjectCode,
            action.BuildNumber,
            action.ProcessedAtUtc ?? clock.UtcNow,
            action.RequestedBy);
        try
        {
            await transport.NotifyPrimaryAsync(primary, notification, cancellationToken);
            action.NotePrimaryNotified(clock.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DeploymentTransportException)
        {
            // Stays marked as needed; the background run tries again until the retention time is over.
        }
    }

    // ---- deploy / redeploy ------------------------------------------------------------------------

    private async Task RunDeployAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var environment = await RequireLocalEnvironmentAsync(action, cancellationToken);
        var options = ReadOptions(action.OptionsJson);
        var package = await LoadPackageAsync(action.DeploymentPackageId, cancellationToken);
        VerifyIntegrity(package);

        var chain = new List<DeploymentPackage>();
        if (options.WithDependencies && action.Type == DeploymentActionType.Deploy)
        {
            chain.AddRange(await MissingDependenciesAsync(package, environment, cancellationToken));
        }
        chain.Add(package);

        HashSet<(DeploymentItemKind, string)>? onlyTheseItems = null;
        if (action.Type == DeploymentActionType.Redeploy)
        {
            onlyTheseItems = await ItemsToRedeployAsync(action, options, cancellationToken);
        }

        var results = new List<DeploymentItemResult>();
        foreach (var packageToDeploy in chain)
        {
            var label = chain.Count > 1 ? $"[{packageToDeploy.ProjectCode} build {packageToDeploy.BuildNumber}] " : string.Empty;
            var packageResults = await DeployPackageAsync(packageToDeploy, action.RequestedBy, options, onlyTheseItems, label, cancellationToken);
            results.AddRange(packageResults);
            var packageFailed = packageResults.Any(result => result.Outcome == ItemOutcome.Failed);
            if (!packageFailed)
            {
                await RecordBuildAsync(environment, packageToDeploy.ProjectCode, packageToDeploy.BuildNumber, action.RequestedBy, options.AllowOlderOverNewer, cancellationToken);
            }
            else
            {
                break;
            }
        }
        action.CompleteWith(results, clock.UtcNow);
        if (action.Status == DeploymentActionStatus.Succeeded && !environment.IsPrimary)
        {
            action.RequirePrimaryNotification();
        }
    }

    private async Task<List<DeploymentItemResult>> DeployPackageAsync(
        DeploymentPackage package,
        string deployer,
        DeploymentOptions options,
        HashSet<(DeploymentItemKind, string)>? onlyTheseItems,
        string label,
        CancellationToken cancellationToken)
    {
        var content = PackageContent.FromJson(package.ContentJson);
        var results = new List<DeploymentItemResult>();
        foreach (var item in content.Items)
        {
            if (onlyTheseItems is not null && !onlyTheseItems.Contains((item.Kind, item.Code)))
            {
                continue;
            }
            var handler = handlers.For(item.Kind);
            var problem = await handler.CheckAsync(item, cancellationToken);
            if (problem is not null)
            {
                results.Add(new DeploymentItemResult(item.Kind, item.Code, ItemOutcome.Failed, label + problem, null));
                continue;
            }
            var skipReason = await LocalOverrideReasonAsync(item, options, cancellationToken);
            if (skipReason is not null)
            {
                results.Add(new DeploymentItemResult(item.Kind, item.Code, ItemOutcome.Skipped, label + skipReason, null));
                continue;
            }
            try
            {
                var applied = await handler.ApplyAsync(item, deployer, clock.UtcNow, cancellationToken);
                if (applied.Outcome != ItemOutcome.Failed)
                {
                    await RememberDeployedAsync(item, package, cancellationToken);
                }
                await db.SaveChangesAsync(cancellationToken);
                results.Add(new DeploymentItemResult(item.Kind, item.Code, applied.Outcome, label + applied.Message, applied.PreviousStateJson));
            }
            catch (DomainException exception)
            {
                results.Add(new DeploymentItemResult(item.Kind, item.Code, ItemOutcome.Failed, label + exception.Message, null));
            }
        }
        return results;
    }

    /// <summary>A reason not to overwrite the item here, or null when it may be deployed.</summary>
    private async Task<string?> LocalOverrideReasonAsync(PackageItem item, DeploymentOptions options, CancellationToken cancellationToken)
    {
        if (options.OverwriteLocalChanges)
        {
            return null;
        }
        var currentHash = await handlers.For(item.Kind).CurrentHashAsync(item.Code, cancellationToken);
        if (currentHash is null || currentHash == item.ContentHash)
        {
            return null;
        }
        var deployed = await db.DeployedItems.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.ItemCode == item.Code, cancellationToken);
        if (deployed is null)
        {
            return "Not deployed: this system already has its own version that no package put here. Choose 'overwrite local changes' to replace it.";
        }
        if (deployed.ContentHash != currentHash)
        {
            return "Not deployed: it was changed here after the last deployment (local override). Choose 'overwrite local changes' to replace it.";
        }
        return null;
    }

    private async Task RememberDeployedAsync(PackageItem item, DeploymentPackage package, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var deployed = await db.DeployedItems.FirstOrDefaultAsync(candidate => candidate.Kind == item.Kind && candidate.ItemCode == item.Code, cancellationToken);
        if (deployed is null)
        {
            db.DeployedItems.Add(new DeployedItem(item.Kind, item.Code, item.ContentHash, package.ProjectCode, package.BuildNumber, package.SourceSite, now));
        }
        else
        {
            deployed.Update(item.ContentHash, package.ProjectCode, package.BuildNumber, package.SourceSite, now);
        }
    }

    private async Task<HashSet<(DeploymentItemKind, string)>> ItemsToRedeployAsync(
        DeploymentAction action,
        DeploymentOptions options,
        CancellationToken cancellationToken)
    {
        var originalActionId = action.RelatedActionId
            ?? throw new DomainException("A redeployment needs the deployment it repeats.");
        var original = await db.DeploymentActions.AsNoTracking()
            .Include(candidate => candidate.Results)
            .FirstAsync(candidate => candidate.Id == originalActionId, cancellationToken);
        var items = new HashSet<(DeploymentItemKind, string)>();
        foreach (var result in original.Results)
        {
            var retry = result.Outcome == ItemOutcome.Failed
                || (result.Outcome == ItemOutcome.Skipped && options.OverwriteLocalChanges)
                || options.ReprocessSucceededItems;
            if (retry)
            {
                items.Add((result.Kind, result.ItemCode));
            }
        }
        if (items.Count == 0)
        {
            throw new DomainException("Nothing to redeploy: no item failed or was skipped.");
        }
        return items;
    }

    private async Task<List<DeploymentPackage>> MissingDependenciesAsync(
        DeploymentPackage package,
        DeploymentEnvironment environment,
        CancellationToken cancellationToken)
    {
        var ordered = new List<DeploymentPackage>();
        var visiting = new HashSet<Guid>();
        await CollectMissingAsync(package, environment, ordered, visiting, cancellationToken);
        ordered.Remove(package);
        return ordered;
    }

    private async Task CollectMissingAsync(
        DeploymentPackage package,
        DeploymentEnvironment environment,
        List<DeploymentPackage> ordered,
        HashSet<Guid> visiting,
        CancellationToken cancellationToken)
    {
        if (!visiting.Add(package.Id))
        {
            return;
        }
        foreach (var dependency in package.Dependencies)
        {
            if (await IsBuildInPlaceAsync(environment.Id, dependency.RequiredProjectCode, dependency.RequiredBuildNumber, cancellationToken))
            {
                continue;
            }
            var dependencyPackage = await db.DeploymentPackages.AsNoTracking()
                .Include(candidate => candidate.Dependencies)
                .Where(candidate => candidate.ProjectCode == dependency.RequiredProjectCode && candidate.BuildNumber == dependency.RequiredBuildNumber)
                .OrderBy(candidate => candidate.Origin)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new DomainException(
                    $"Package {dependency.RequiredProjectCode} build {dependency.RequiredBuildNumber} is needed first but is not in the package repository. Load or receive it.");
            await CollectMissingAsync(dependencyPackage, environment, ordered, visiting, cancellationToken);
        }
        ordered.Add(package);
    }

    // ---- rollback ----------------------------------------------------------------------------------

    private async Task RunRollbackAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var environment = await RequireLocalEnvironmentAsync(action, cancellationToken);
        var originalActionId = action.RelatedActionId ?? throw new DomainException("A rollback needs the deployment it undoes.");
        var original = await db.DeploymentActions
            .Include(candidate => candidate.Results)
            .FirstAsync(candidate => candidate.Id == originalActionId, cancellationToken);
        var results = new List<DeploymentItemResult>();
        var restorableResults = original.Results
            .Where(result => result.Outcome is ItemOutcome.Created or ItemOutcome.Updated)
            .Reverse()
            .ToList();
        foreach (var restorable in restorableResults)
        {
            var handler = handlers.For(restorable.Kind);
            try
            {
                var message = await handler.RestoreAsync(restorable.ItemCode, restorable.PreviousStateJson, action.RequestedBy, clock.UtcNow, cancellationToken);
                var hashAfterRestore = await handler.CurrentHashAsync(restorable.ItemCode, cancellationToken);
                var deployed = await db.DeployedItems.FirstOrDefaultAsync(
                    candidate => candidate.Kind == restorable.Kind && candidate.ItemCode == restorable.ItemCode,
                    cancellationToken);
                if (deployed is not null && hashAfterRestore is not null)
                {
                    deployed.Update(hashAfterRestore, deployed.ProjectCode, deployed.BuildNumber, deployed.SourceSite, clock.UtcNow);
                }
                await db.SaveChangesAsync(cancellationToken);
                results.Add(new DeploymentItemResult(restorable.Kind, restorable.ItemCode, ItemOutcome.Restored, message, null));
            }
            catch (DomainException exception)
            {
                results.Add(new DeploymentItemResult(restorable.Kind, restorable.ItemCode, ItemOutcome.Failed, exception.Message, null));
            }
        }
        action.CompleteWith(results, clock.UtcNow);
        if (action.Status == DeploymentActionStatus.Succeeded)
        {
            original.MarkRolledBack(action.Id);
            action.RelateTo(original.Id);
            await RestorePreviousBuildAsync(environment, original, cancellationToken);
        }
    }

    private async Task RestorePreviousBuildAsync(DeploymentEnvironment environment, DeploymentAction rolledBack, CancellationToken cancellationToken)
    {
        var previousAction = await db.DeploymentActions.AsNoTracking()
            .Where(candidate => candidate.EnvironmentId == environment.Id
                && candidate.ProjectCode == rolledBack.ProjectCode
                && candidate.Id != rolledBack.Id
                && candidate.ProcessedAtUtc != null
                && candidate.ProcessedAtUtc < rolledBack.ProcessedAtUtc
                && candidate.Status == DeploymentActionStatus.Succeeded
                && (candidate.Type == DeploymentActionType.Deploy || candidate.Type == DeploymentActionType.Redeploy || candidate.Type == DeploymentActionType.MarkAsDeployed))
            .OrderByDescending(candidate => candidate.ProcessedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var build = await db.EnvironmentBuilds.FirstOrDefaultAsync(
            candidate => candidate.EnvironmentId == environment.Id && candidate.ProjectCode == rolledBack.ProjectCode,
            cancellationToken);
        if (build is null)
        {
            return;
        }
        if (previousAction is null)
        {
            db.EnvironmentBuilds.Remove(build);
        }
        else
        {
            build.Update(previousAction.BuildNumber, previousAction.ProcessedAtUtc ?? clock.UtcNow, previousAction.RequestedBy);
        }
    }

    // ---- mark as deployed, send --------------------------------------------------------------------

    private async Task RunMarkAsDeployedAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var environment = await db.DeploymentEnvironments.FirstAsync(candidate => candidate.Id == action.EnvironmentId, cancellationToken);
        if (environment.IsLocal)
        {
            await RecordBuildAsync(environment, action.ProjectCode, action.BuildNumber, action.RequestedBy, allowOlderOverNewer: true, cancellationToken);
        }
        action.CompleteWithoutItems(clock.UtcNow, null);
        if (environment.IsLocal && !environment.IsPrimary)
        {
            action.RequirePrimaryNotification();
        }
    }

    private async Task RunSendAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var target = await db.DeploymentEnvironments.AsNoTracking().FirstAsync(candidate => candidate.Id == action.EnvironmentId, cancellationToken);
        var options = ReadOptions(action.OptionsJson);
        var package = await LoadPackageAsync(action.DeploymentPackageId, cancellationToken);
        VerifyIntegrity(package);
        var remotePackageId = await transport.SendPackageAsync(target, new PackageFile(package.ContentJson, package.Checksum), cancellationToken);
        if (options.DeployAfterSend)
        {
            await transport.DeployOnRemoteAsync(target, remotePackageId, options, cancellationToken);
        }
        action.CompleteWithoutItems(clock.UtcNow, remotePackageId.ToString());
    }

    // ---- shared helpers ----------------------------------------------------------------------------

    internal async Task<bool> IsBuildInPlaceAsync(Guid environmentId, string projectCode, int buildNumber, CancellationToken cancellationToken)
    {
        return await db.DeploymentActions.AsNoTracking().AnyAsync(
            action => action.EnvironmentId == environmentId
                && action.ProjectCode == projectCode
                && action.BuildNumber == buildNumber
                && action.Status == DeploymentActionStatus.Succeeded
                && (action.Type == DeploymentActionType.Deploy
                    || action.Type == DeploymentActionType.Redeploy
                    || action.Type == DeploymentActionType.MarkAsDeployed),
            cancellationToken);
    }

    private async Task RecordBuildAsync(
        DeploymentEnvironment environment,
        string projectCode,
        int buildNumber,
        string deployedBy,
        bool allowOlderOverNewer,
        CancellationToken cancellationToken)
    {
        var build = await db.EnvironmentBuilds.FirstOrDefaultAsync(
            candidate => candidate.EnvironmentId == environment.Id && candidate.ProjectCode == projectCode,
            cancellationToken);
        if (build is null)
        {
            db.EnvironmentBuilds.Add(new EnvironmentBuild(environment.Id, projectCode, buildNumber, clock.UtcNow, deployedBy));
        }
        else if (buildNumber >= build.BuildNumber || allowOlderOverNewer)
        {
            build.Update(buildNumber, clock.UtcNow, deployedBy);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<DeploymentEnvironment> RequireLocalEnvironmentAsync(DeploymentAction action, CancellationToken cancellationToken)
    {
        var environment = await db.DeploymentEnvironments.FirstAsync(candidate => candidate.Id == action.EnvironmentId, cancellationToken);
        if (!environment.IsLocal)
        {
            throw new DomainException($"{environment.Code} is another system. Send the package there; it is deployed by that system.");
        }
        return environment;
    }

    private async Task<DeploymentPackage> LoadPackageAsync(Guid packageId, CancellationToken cancellationToken)
    {
        return await db.DeploymentPackages.AsNoTracking()
            .Include(package => package.Dependencies)
            .FirstOrDefaultAsync(package => package.Id == packageId, cancellationToken)
            ?? throw new DomainException("The package is no longer in the repository.");
    }

    private static void VerifyIntegrity(DeploymentPackage package)
    {
        if (!string.Equals(PackageContent.ChecksumOf(package.ContentJson), package.Checksum, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException($"Package {package.ProjectCode} build {package.BuildNumber} fails its checksum test; it was changed after it was made.");
        }
    }

    internal int NotificationRetentionDays => settings.Value.NotificationRetentionDays;
}
