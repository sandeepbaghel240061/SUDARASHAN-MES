using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment;

public interface IDeploymentLandscapeService
{
    /// <summary>Which build of every project is in place on every environment (the global deployment view).</summary>
    Task<LandscapeDto> LandscapeAsync(CancellationToken cancellationToken = default);

    Task<DeploymentDashboardDto> DashboardAsync(CancellationToken cancellationToken = default);

    /// <summary>Items on this system that were changed locally after a package put them here.</summary>
    Task<IReadOnlyList<LocalOverrideDto>> LocalOverridesAsync(CancellationToken cancellationToken = default);

    /// <summary>Takes in the report of another installation that a package was deployed there.</summary>
    Task RecordNotificationAsync(DeploymentNotificationRequest request, CancellationToken cancellationToken = default);
}

/// <summary>The global view: what is deployed where, what waits, what failed and where local changes override packages.</summary>
internal sealed class DeploymentLandscapeService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ItemHandlers handlers,
    DeploymentSite site) : IDeploymentLandscapeService
{
    public async Task<LandscapeDto> LandscapeAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        await site.LocalEnvironmentAsync(cancellationToken);
        var environments = await db.DeploymentEnvironments.AsNoTracking()
            .Where(environment => environment.IsActive)
            .OrderBy(environment => environment.Kind)
            .ThenBy(environment => environment.Code)
            .ToListAsync(cancellationToken);
        var builds = await db.EnvironmentBuilds.AsNoTracking().ToListAsync(cancellationToken);
        var newestBuilds = await db.DeploymentPackages.AsNoTracking()
            .GroupBy(package => new { package.ProjectCode })
            .Select(group => new { group.Key.ProjectCode, NewestBuild = group.Max(package => package.BuildNumber) })
            .ToListAsync(cancellationToken);
        var projectNames = await db.DeploymentPackages.AsNoTracking()
            .Select(package => new { package.ProjectCode, package.ProjectName, package.BuildNumber })
            .ToListAsync(cancellationToken);

        var rows = new List<LandscapeRowDto>();
        foreach (var newest in newestBuilds.OrderBy(entry => entry.ProjectCode))
        {
            var projectName = projectNames
                .Where(entry => entry.ProjectCode == newest.ProjectCode)
                .OrderByDescending(entry => entry.BuildNumber)
                .First().ProjectName;
            var cells = new List<LandscapeCellDto>();
            foreach (var environment in environments)
            {
                var build = builds.FirstOrDefault(candidate => candidate.EnvironmentId == environment.Id && candidate.ProjectCode == newest.ProjectCode);
                if (build is null)
                {
                    cells.Add(new LandscapeCellDto(environment.Code, null, null, LandscapeState.NotDeployed));
                }
                else
                {
                    var state = build.BuildNumber >= newest.NewestBuild ? LandscapeState.UpToDate : LandscapeState.Behind;
                    cells.Add(new LandscapeCellDto(environment.Code, build.BuildNumber, build.DeployedAtUtc, state));
                }
            }
            rows.Add(new LandscapeRowDto(newest.ProjectCode, projectName, newest.NewestBuild, cells));
        }
        return new LandscapeDto(environments.Select(DeploymentEnvironmentService.ToDto).ToList(), rows);
    }

    public async Task<DeploymentDashboardDto> DashboardAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var projectCount = await db.DeploymentProjects.CountAsync(cancellationToken);
        var packageCount = await db.DeploymentPackages.CountAsync(cancellationToken);
        var pendingApproval = await db.DeploymentActions.CountAsync(action => action.Status == DeploymentActionStatus.PendingApproval, cancellationToken);
        var scheduled = await db.DeploymentActions.CountAsync(action => action.Status == DeploymentActionStatus.Scheduled, cancellationToken);
        var failed = await db.DeploymentActions.CountAsync(action => action.Status == DeploymentActionStatus.Failed, cancellationToken);
        var overrides = await LocalOverridesCoreAsync(cancellationToken);
        var recent = await db.DeploymentActions.AsNoTracking()
            .OrderByDescending(action => action.RequestedAtUtc)
            .Take(10)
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
        return new DeploymentDashboardDto(projectCount, packageCount, pendingApproval, scheduled, failed, overrides.Count, recent);
    }

    public async Task<IReadOnlyList<LocalOverrideDto>> LocalOverridesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        return await LocalOverridesCoreAsync(cancellationToken);
    }

    public async Task RecordNotificationAsync(DeploymentNotificationRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var environmentCode = Guard.Code(request.EnvironmentCode, "Environment");
        var environment = await db.DeploymentEnvironments.FirstOrDefaultAsync(candidate => candidate.Code == environmentCode, cancellationToken)
            ?? throw new DomainException($"Environment {environmentCode} is not registered here. Register it before it reports deployments.");
        if (environment.IsLocal)
        {
            throw new DomainException("A deployment on this system is recorded when it happens; it needs no notification.");
        }
        var projectCode = Guard.Code(request.ProjectCode, "Project code");
        var build = await db.EnvironmentBuilds.FirstOrDefaultAsync(
            candidate => candidate.EnvironmentId == environment.Id && candidate.ProjectCode == projectCode,
            cancellationToken);
        if (build is null)
        {
            db.EnvironmentBuilds.Add(new EnvironmentBuild(environment.Id, projectCode, request.BuildNumber, request.DeployedAtUtc, request.DeployedBy));
        }
        else if (request.DeployedAtUtc >= build.DeployedAtUtc)
        {
            build.Update(request.BuildNumber, request.DeployedAtUtc, request.DeployedBy);
        }
        environment.NoteNotification(clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(DeploymentEnvironment),
            environment.Id.ToString(),
            $"{environment.Code} reported {projectCode} build {request.BuildNumber} deployed");
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<LocalOverrideDto>> LocalOverridesCoreAsync(CancellationToken cancellationToken)
    {
        var deployedItems = await db.DeployedItems.AsNoTracking().OrderBy(item => item.ItemCode).ToListAsync(cancellationToken);
        var overrides = new List<LocalOverrideDto>();
        foreach (var deployed in deployedItems)
        {
            var currentHash = await handlers.For(deployed.Kind).CurrentHashAsync(deployed.ItemCode, cancellationToken);
            if (currentHash is not null && currentHash != deployed.ContentHash)
            {
                overrides.Add(new LocalOverrideDto(deployed.Kind, deployed.ItemCode, deployed.ProjectCode, deployed.BuildNumber, deployed.SourceSite, deployed.DeployedAtUtc));
            }
        }
        return overrides;
    }
}
