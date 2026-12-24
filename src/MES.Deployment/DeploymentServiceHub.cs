using System.Reflection;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

public interface IDeploymentServiceHub
{
    Task<ServiceHubDto> OverviewAsync(CancellationToken cancellationToken = default);

    Task<ServiceDto> RegisterAsync(ServiceRequest request, CancellationToken cancellationToken = default);

    Task<ServiceDto> UpdateAsync(Guid serviceId, ServiceRequest request, CancellationToken cancellationToken = default);

    Task<ServiceDto> SetActiveAsync(Guid serviceId, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Checks the health of one service now (or of every active service when no id is given).</summary>
    Task<IReadOnlyList<ServiceDto>> CheckNowAsync(Guid? serviceId, CancellationToken cancellationToken = default);

    /// <summary>How the builds a service reports differ from the builds the hub expects it to hold.</summary>
    Task<ServiceDriftDto> DriftAsync(Guid serviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServiceEventDto>> EventsAsync(Guid serviceId, int take, CancellationToken cancellationToken = default);

    /// <summary>A service reports in on its own (version and builds).</summary>
    Task<ServiceDto> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a package to every registered service that holds packages (optionally deploying it there).</summary>
    Task<PushResultDto> PushPackageAsync(PushRequest request, CancellationToken cancellationToken = default);

    /// <summary>What this installation tells the hub about itself: version and the builds it holds.</summary>
    Task<NodeInfoDto> NodeInfoAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The hub side of the Global Process Manager: a registry of every service (MES API instances, portal, Process
/// Builder, edge gateway, integration services, other sites) with health checks, version, the builds each one holds,
/// drift against what the hub expects, and push of packages to every service that holds them.
/// </summary>
internal sealed class DeploymentServiceHub(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IPackageTransport transport,
    DeploymentSite site,
    IOptions<DeploymentSettings> settings) : IDeploymentServiceHub
{
    // ---- registry -------------------------------------------------------------------------------

    public async Task<ServiceHubDto> OverviewAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var services = await db.ManagedServices.AsNoTracking().OrderBy(service => service.Kind).ThenBy(service => EF.Property<string>(service, "Code")).ToListAsync(cancellationToken);
        var environmentCodes = await EnvironmentCodesAsync(cancellationToken);
        var expectedBuilds = await ExpectedBuildsByEnvironmentAsync(cancellationToken);
        var dtos = services.Select(service => ToDto(service, environmentCodes, ComputeSyncStatus(service, ExpectedFor(service, expectedBuilds)))).ToList();
        var recentEvents = await db.ServiceEvents.AsNoTracking()
            .OrderByDescending(serviceEvent => serviceEvent.OccurredAtUtc)
            .Take(15)
            .Select(serviceEvent => new ServiceEventDto(serviceEvent.Id, serviceEvent.Kind, serviceEvent.IsSuccess, serviceEvent.Message, serviceEvent.OccurredAtUtc))
            .ToListAsync(cancellationToken);
        var activeServices = dtos.Where(service => service.IsActive).ToList();
        return new ServiceHubDto(
            dtos,
            activeServices.Count(service => service.Health == ServiceHealth.Healthy),
            activeServices.Count(service => service.Health == ServiceHealth.Degraded),
            activeServices.Count(service => service.Health == ServiceHealth.Down),
            activeServices.Count(service => service.SyncStatus == ServiceSyncStatus.Drifted),
            recentEvents);
    }

    public async Task<ServiceDto> RegisterAsync(ServiceRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var environmentId = await EnvironmentIdForAsync(request.EnvironmentCode, cancellationToken);
        var service = new ManagedService(
            request.Code,
            request.Name,
            request.Kind,
            request.BaseAddress,
            request.HealthPath,
            environmentId,
            request.SecretName,
            request.AcceptsPackages);
        if (await db.ManagedServices.AnyAsync(existing => existing.Code == service.Code, cancellationToken))
        {
            throw new ConflictException($"A service with code {service.Code} is already registered.");
        }
        db.ManagedServices.Add(service);
        audit.Record(AuditAction.Created, nameof(ManagedService), service.Id.ToString(), $"Registered service {service.Code} ({service.Kind}) at {service.BaseAddress}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(service, cancellationToken);
    }

    public async Task<ServiceDto> UpdateAsync(Guid serviceId, ServiceRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var service = await LoadAsync(serviceId, cancellationToken);
        var environmentId = await EnvironmentIdForAsync(request.EnvironmentCode, cancellationToken);
        service.Change(request.Name, request.Kind, request.BaseAddress, request.HealthPath, environmentId, request.SecretName, request.AcceptsPackages);
        audit.Record(AuditAction.Updated, nameof(ManagedService), service.Id.ToString(), $"Changed service {service.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(service, cancellationToken);
    }

    public async Task<ServiceDto> SetActiveAsync(Guid serviceId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var service = await LoadAsync(serviceId, cancellationToken);
        service.SetActive(isActive);
        audit.Record(AuditAction.Updated, nameof(ManagedService), service.Id.ToString(), $"Service {service.Code} {(isActive ? "switched on" : "switched off")}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(service, cancellationToken);
    }

    // ---- health and builds ----------------------------------------------------------------------

    public async Task<IReadOnlyList<ServiceDto>> CheckNowAsync(Guid? serviceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var services = await db.ManagedServices
            .Where(service => service.IsActive && (serviceId == null || service.Id == serviceId))
            .ToListAsync(cancellationToken);
        if (serviceId is not null && services.Count == 0)
        {
            throw new NotFoundException(nameof(ManagedService), serviceId.Value);
        }
        foreach (var service in services)
        {
            await CheckAsync(service, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        var result = new List<ServiceDto>();
        foreach (var service in services)
        {
            result.Add(await ToDtoAsync(service, cancellationToken));
        }
        return result;
    }

    /// <summary>Background round: checks every active service that has not been checked for a while.</summary>
    internal async Task<int> CheckDueServicesAsync(CancellationToken cancellationToken)
    {
        var dueBefore = clock.UtcNow.AddSeconds(-Math.Max(5, settings.Value.ServiceCheckIntervalSeconds));
        var services = await db.ManagedServices
            .Where(service => service.IsActive && (service.LastCheckedAtUtc == null || service.LastCheckedAtUtc <= dueBefore))
            .OrderBy(service => service.LastCheckedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        foreach (var service in services)
        {
            await CheckAsync(service, cancellationToken);
        }
        if (services.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        return services.Count;
    }

    private async Task CheckAsync(ManagedService service, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var expectedBuilds = await ExpectedBuildsByEnvironmentAsync(cancellationToken);
        var healthBefore = service.Health;
        var syncBefore = ComputeSyncStatus(service, ExpectedFor(service, expectedBuilds));

        var probe = await transport.ProbeAsync(service, cancellationToken);
        service.NoteHealthCheck(probe.IsAlive, probe.Version, probe.Error, now, settings.Value.ServiceFailuresBeforeDown);
        if (probe.NodeInfo is not null)
        {
            service.NoteReport(probe.NodeInfo.Version, probe.NodeInfo.Builds, now);
        }
        else if (probe.IsAlive && service.AcceptsPackages && expectedBuilds.IsOnThisSystem(service))
        {
            // An API of this installation shares its database, so it holds exactly the builds recorded here.
            service.NoteReport(null, expectedBuilds.For(service), now);
        }

        if (service.Health != healthBefore && healthBefore != ServiceHealth.Unknown)
        {
            db.ServiceEvents.Add(new ServiceEvent(
                service.Id,
                "Health",
                service.Health == ServiceHealth.Healthy,
                $"{service.Code} is now {service.Health}" + (probe.Error is null ? string.Empty : $": {probe.Error}"),
                now));
        }
        var syncAfter = ComputeSyncStatus(service, ExpectedFor(service, expectedBuilds));
        if (syncAfter != syncBefore && (syncAfter == ServiceSyncStatus.Drifted || syncBefore == ServiceSyncStatus.Drifted))
        {
            db.ServiceEvents.Add(new ServiceEvent(
                service.Id,
                "Drift",
                syncAfter != ServiceSyncStatus.Drifted,
                syncAfter == ServiceSyncStatus.Drifted ? $"{service.Code} no longer holds the builds expected for it" : $"{service.Code} is back in step",
                now));
        }
    }

    public async Task<ServiceDto> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var code = Guard.Code(request.ServiceCode, "Service code");
        var service = await db.ManagedServices.FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken)
            ?? throw new DomainException($"Service {code} is not registered with the hub. Register it before it reports in.");
        var now = clock.UtcNow;
        service.NoteHealthCheck(isAlive: true, request.Version, error: null, now, settings.Value.ServiceFailuresBeforeDown);
        service.NoteReport(request.Version, request.Builds, now);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(service, cancellationToken);
    }

    public async Task<NodeInfoDto> NodeInfoAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var local = await site.LocalEnvironmentAsync(cancellationToken);
        var builds = await db.EnvironmentBuilds.AsNoTracking()
            .Where(build => build.EnvironmentId == local.Id)
            .ToListAsync(cancellationToken);
        return new NodeInfoDto(
            local.Code,
            CurrentVersion(),
            builds.ToDictionary(build => build.ProjectCode, build => build.BuildNumber, StringComparer.OrdinalIgnoreCase));
    }

    public static string? CurrentVersion()
    {
        return Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3);
    }

    // ---- drift ----------------------------------------------------------------------------------

    public async Task<ServiceDriftDto> DriftAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var service = await db.ManagedServices.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == serviceId, cancellationToken)
            ?? throw new NotFoundException(nameof(ManagedService), serviceId);
        var expected = ExpectedFor(service, await ExpectedBuildsByEnvironmentAsync(cancellationToken));
        return new ServiceDriftDto(service.Code, service.Name, ComputeSyncStatus(service, expected), CompareBuilds(expected, service.ReportedBuildMap()));
    }

    public async Task<IReadOnlyList<ServiceEventDto>> EventsAsync(Guid serviceId, int take, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        return await db.ServiceEvents.AsNoTracking()
            .Where(serviceEvent => serviceEvent.ServiceId == serviceId)
            .OrderByDescending(serviceEvent => serviceEvent.OccurredAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .Select(serviceEvent => new ServiceEventDto(serviceEvent.Id, serviceEvent.Kind, serviceEvent.IsSuccess, serviceEvent.Message, serviceEvent.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    internal static IReadOnlyList<DriftDto> CompareBuilds(IReadOnlyDictionary<string, int> expected, IReadOnlyDictionary<string, int> reported)
    {
        var drift = new List<DriftDto>();
        foreach (var (projectCode, expectedBuild) in expected.OrderBy(entry => entry.Key))
        {
            if (!reported.TryGetValue(projectCode, out var reportedBuild))
            {
                drift.Add(new DriftDto(projectCode, expectedBuild, null, DriftKind.Missing));
            }
            else if (reportedBuild < expectedBuild)
            {
                drift.Add(new DriftDto(projectCode, expectedBuild, reportedBuild, DriftKind.Behind));
            }
            else if (reportedBuild > expectedBuild)
            {
                drift.Add(new DriftDto(projectCode, expectedBuild, reportedBuild, DriftKind.Ahead));
            }
        }
        return drift;
    }

    internal static ServiceSyncStatus ComputeSyncStatus(ManagedService service, IReadOnlyDictionary<string, int> expected)
    {
        if (!service.AcceptsPackages)
        {
            return ServiceSyncStatus.NotApplicable;
        }
        if (service.Health == ServiceHealth.Down)
        {
            return ServiceSyncStatus.Unreachable;
        }
        if (!service.HasReportedBuilds)
        {
            return ServiceSyncStatus.Unknown;
        }
        return CompareBuilds(expected, service.ReportedBuildMap()).Count == 0 ? ServiceSyncStatus.InSync : ServiceSyncStatus.Drifted;
    }

    // ---- push -----------------------------------------------------------------------------------

    public async Task<PushResultDto> PushPackageAsync(PushRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Deploy, cancellationToken);
        var package = await db.DeploymentPackages.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == request.PackageId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentPackage), request.PackageId);
        var local = await site.LocalEnvironmentAsync(cancellationToken);
        var wantedCodes = request.ServiceCodes?.Select(code => code.Trim().ToUpperInvariant()).ToHashSet();
        var services = await db.ManagedServices
            .Where(service => service.IsActive && service.AcceptsPackages)
            .ToListAsync(cancellationToken);
        var file = new PackageFile(package.ContentJson, package.Checksum);
        var results = new List<PushServiceResultDto>();
        foreach (var service in services.Where(service => wantedCodes is null || wantedCodes.Contains(service.Code)).OrderBy(service => service.Code))
        {
            results.Add(await PushToServiceAsync(service, file, package.ProjectCode, package.BuildNumber, request.DeployAfterSend, local.Id, cancellationToken));
        }
        await db.SaveChangesAsync(cancellationToken);
        return new PushResultDto(package.Id, package.ProjectCode, package.BuildNumber, results);
    }

    private async Task<PushServiceResultDto> PushToServiceAsync(
        ManagedService service,
        PackageFile file,
        string projectCode,
        int buildNumber,
        bool deployAfterSend,
        Guid localEnvironmentId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        if (service.EnvironmentId is null || service.EnvironmentId == localEnvironmentId)
        {
            return new PushServiceResultDto(service.Code, "Skipped", "This service shares the database of this system; deploy the package here instead.");
        }
        try
        {
            var remotePackageId = await transport.SendPackageToServiceAsync(service, file, cancellationToken);
            var outcome = "Sent";
            if (deployAfterSend)
            {
                await transport.DeployOnServiceAsync(service, remotePackageId, new DeploymentOptions(true, false, false, false, false, "Pushed by the Global Process Manager"), cancellationToken);
                outcome = "Deployed";
            }
            var message = $"{projectCode} build {buildNumber} {outcome.ToLowerInvariant()} on {service.Code}.";
            service.NotePush(message, now);
            db.ServiceEvents.Add(new ServiceEvent(service.Id, "Push", true, message, now));
            return new PushServiceResultDto(service.Code, outcome, message);
        }
        catch (DeploymentTransportException exception)
        {
            var message = $"{projectCode} build {buildNumber} could not be pushed to {service.Code}: {exception.Message}";
            service.NotePush(message, now);
            db.ServiceEvents.Add(new ServiceEvent(service.Id, "Push", false, message, now));
            return new PushServiceResultDto(service.Code, "Failed", exception.Message);
        }
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<ManagedService> LoadAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        return await db.ManagedServices.FirstOrDefaultAsync(service => service.Id == serviceId, cancellationToken)
            ?? throw new NotFoundException(nameof(ManagedService), serviceId);
    }

    private async Task<Guid?> EnvironmentIdForAsync(string? environmentCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(environmentCode))
        {
            return null;
        }
        var code = Guard.Code(environmentCode, "Environment");
        var environment = await db.DeploymentEnvironments.FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken)
            ?? throw new DomainException($"Environment {code} is not registered.");
        return environment.Id;
    }

    private async Task<Dictionary<Guid, string>> EnvironmentCodesAsync(CancellationToken cancellationToken)
    {
        return await db.DeploymentEnvironments.AsNoTracking().ToDictionaryAsync(environment => environment.Id, environment => environment.Code, cancellationToken);
    }

    /// <summary>The builds the hub believes each environment holds, from deployments and the reports of other sites.</summary>
    private async Task<ExpectedBuilds> ExpectedBuildsByEnvironmentAsync(CancellationToken cancellationToken)
    {
        var local = await site.LocalEnvironmentAsync(cancellationToken);
        var builds = await db.EnvironmentBuilds.AsNoTracking().ToListAsync(cancellationToken);
        var byEnvironment = builds
            .GroupBy(build => build.EnvironmentId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyDictionary<string, int>)group.ToDictionary(build => build.ProjectCode, build => build.BuildNumber, StringComparer.OrdinalIgnoreCase));
        return new ExpectedBuilds(local.Id, byEnvironment);
    }

    private static IReadOnlyDictionary<string, int> ExpectedFor(ManagedService service, ExpectedBuilds expectedBuilds)
    {
        return expectedBuilds.For(service);
    }

    private async Task<ServiceDto> ToDtoAsync(ManagedService service, CancellationToken cancellationToken)
    {
        var expected = ExpectedFor(service, await ExpectedBuildsByEnvironmentAsync(cancellationToken));
        return ToDto(service, await EnvironmentCodesAsync(cancellationToken), ComputeSyncStatus(service, expected));
    }

    private static ServiceDto ToDto(ManagedService service, Dictionary<Guid, string> environmentCodes, ServiceSyncStatus syncStatus)
    {
        var environmentCode = service.EnvironmentId is { } environmentId && environmentCodes.TryGetValue(environmentId, out var code) ? code : null;
        return new ServiceDto(
            service.Id,
            service.Code,
            service.Name,
            service.Kind,
            service.BaseAddress,
            service.HealthPath,
            environmentCode,
            service.SecretName,
            service.AcceptsPackages,
            service.IsActive,
            service.Health,
            service.Version,
            service.LastCheckedAtUtc,
            service.LastHealthyAtUtc,
            service.LastReportAtUtc,
            service.ConsecutiveFailures,
            service.LastError,
            syncStatus,
            service.LastPushAtUtc,
            service.LastPushResult);
    }
}

/// <summary>The builds the hub expects on each environment. A service with no environment belongs to this installation.</summary>
internal sealed class ExpectedBuilds(Guid localEnvironmentId, Dictionary<Guid, IReadOnlyDictionary<string, int>> byEnvironment)
{
    private static readonly IReadOnlyDictionary<string, int> None = new Dictionary<string, int>();

    public bool IsOnThisSystem(ManagedService service) => service.EnvironmentId is null || service.EnvironmentId == localEnvironmentId;

    public IReadOnlyDictionary<string, int> For(ManagedService service)
    {
        var environmentId = service.EnvironmentId ?? localEnvironmentId;
        return byEnvironment.TryGetValue(environmentId, out var builds) ? builds : None;
    }
}
