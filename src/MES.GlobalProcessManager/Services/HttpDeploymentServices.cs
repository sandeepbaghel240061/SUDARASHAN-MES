using MES.Deployment;
using MES.Domain.Deployment;
using MES.Shared.Paging;

namespace MES.GlobalProcessManager.Services;

// The Global Process Manager pages use the service interfaces of the MES.Deployment module. In this application
// each interface is answered by a call to the MES API (api/v1/deployment/...), made with the token of the signed-in
// user. The API host runs the real services and checks every permission.

internal static class QueryText
{
    /// <summary>Adds name=value pairs to a path; pairs with no value are left out.</summary>
    public static string Build(string path, params (string Name, object? Value)[] parameters)
    {
        var pairs = parameters
            .Where(parameter => parameter.Value is not null && !string.IsNullOrWhiteSpace(parameter.Value.ToString()))
            .Select(parameter => $"{parameter.Name}={Uri.EscapeDataString(parameter.Value!.ToString()!)}")
            .ToList();
        return pairs.Count == 0 ? path : path + "?" + string.Join("&", pairs);
    }

    public static (string Name, object? Value)[] PageParameters(PageRequest page)
    {
        return
        [
            ("page", page.Page),
            ("pageSize", page.PageSize),
            ("search", page.Search),
            ("includeInactive", page.IncludeInactive.ToString().ToLowerInvariant()),
        ];
    }
}

internal sealed class HttpDeploymentEnvironmentService(GpmApiClient api) : IDeploymentEnvironmentService
{
    public async Task<IReadOnlyList<EnvironmentDto>> ListAsync(CancellationToken cancellationToken = default)
        => await api.GetAsync<List<EnvironmentDto>>("deployment/environments", cancellationToken);

    public Task<EnvironmentDto> CreateAsync(EnvironmentRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<EnvironmentDto>(HttpMethod.Post, "deployment/environments", request, cancellationToken);

    public Task<EnvironmentDto> UpdateAsync(Guid environmentId, EnvironmentRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<EnvironmentDto>(HttpMethod.Put, $"deployment/environments/{environmentId}", request, cancellationToken);

    public Task<EnvironmentDto> SetActiveAsync(Guid environmentId, bool isActive, CancellationToken cancellationToken = default)
        => api.SendAsync<EnvironmentDto>(HttpMethod.Post, $"deployment/environments/{environmentId}/active", new { Active = isActive }, cancellationToken);
}

internal sealed class HttpDeploymentProjectService(GpmApiClient api) : IDeploymentProjectService
{
    public async Task<IReadOnlyList<ProjectSummaryDto>> ListAsync(string? search, CancellationToken cancellationToken = default)
        => await api.GetAsync<List<ProjectSummaryDto>>(QueryText.Build("deployment/projects", ("search", search)), cancellationToken);

    public Task<ProjectDto> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
        => api.GetAsync<ProjectDto>($"deployment/projects/{projectId}", cancellationToken);

    public Task<ProjectDto> CreateAsync(ProjectRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Post, "deployment/projects", request, cancellationToken);

    public Task<ProjectDto> UpdateAsync(Guid projectId, ProjectRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Put, $"deployment/projects/{projectId}", request, cancellationToken);

    public async Task<IReadOnlyList<ItemSummaryDto>> SearchItemsAsync(DeploymentItemKind? kind, string? search, CancellationToken cancellationToken = default)
        => await api.GetAsync<List<ItemSummaryDto>>(
            QueryText.Build("deployment/projects/items", ("kind", kind), ("search", search)),
            cancellationToken);

    public Task<ProjectDto> AddItemAsync(Guid projectId, AddProjectItemRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Post, $"deployment/projects/{projectId}/items", request, cancellationToken);

    public Task<ProjectDto> RemoveItemAsync(Guid projectId, Guid itemId, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Delete, $"deployment/projects/{projectId}/items/{itemId}", null, cancellationToken);

    public Task<ProjectDto> SetItemIgnoredAsync(Guid projectId, Guid itemId, bool isIgnored, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Post, $"deployment/projects/{projectId}/items/{itemId}/ignore", new { Active = isIgnored }, cancellationToken);

    public Task<ProjectDto> AddRequiredProjectAsync(Guid projectId, RequiredProjectRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(HttpMethod.Post, $"deployment/projects/{projectId}/requirements", request, cancellationToken);

    public Task<ProjectDto> RemoveRequiredProjectAsync(Guid projectId, string requiredProjectCode, CancellationToken cancellationToken = default)
        => api.SendAsync<ProjectDto>(
            HttpMethod.Delete,
            $"deployment/projects/{projectId}/requirements/{Uri.EscapeDataString(requiredProjectCode)}",
            null,
            cancellationToken);

    public async Task<IReadOnlyList<DetectedChangeDto>> DetectChangesAsync(Guid projectId, CancellationToken cancellationToken = default)
        => await api.GetAsync<List<DetectedChangeDto>>($"deployment/projects/{projectId}/changes", cancellationToken);
}

internal sealed class HttpDeploymentPackageService(GpmApiClient api) : IDeploymentPackageService
{
    public Task<PagedResult<PackageSummaryDto>> ListAsync(PackageFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        var parameters = QueryText.PageParameters(page)
            .Concat([("projectCode", (object?)filter.ProjectCode), ("origin", filter.Origin)])
            .ToArray();
        return api.GetAsync<PagedResult<PackageSummaryDto>>(QueryText.Build("deployment/packages", parameters), cancellationToken);
    }

    public Task<PackageDto> GetAsync(Guid packageId, CancellationToken cancellationToken = default)
        => api.GetAsync<PackageDto>($"deployment/packages/{packageId}", cancellationToken);

    public Task<PackageDto> GenerateAsync(GeneratePackageRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<PackageDto>(HttpMethod.Post, "deployment/packages/generate", request, cancellationToken);

    public Task<PackageFile> ExportAsync(Guid packageId, CancellationToken cancellationToken = default)
        => api.GetAsync<PackageFile>($"deployment/packages/{packageId}/file", cancellationToken);

    public Task<PackageDto> LoadAsync(PackageFile file, CancellationToken cancellationToken = default)
        => api.SendAsync<PackageDto>(HttpMethod.Post, "deployment/packages/load", file, cancellationToken);

    public Task<PackageDto> ReceiveAsync(PackageFile file, CancellationToken cancellationToken = default)
        => api.SendAsync<PackageDto>(HttpMethod.Post, "deployment/packages/receive", file, cancellationToken);

    public Task<PackageComparisonDto> CompareAsync(Guid packageId, CancellationToken cancellationToken = default)
        => api.GetAsync<PackageComparisonDto>($"deployment/packages/{packageId}/compare", cancellationToken);
}

internal sealed class HttpDeploymentActionService(GpmApiClient api) : IDeploymentActionService
{
    public Task<PagedResult<ActionSummaryDto>> ListAsync(ActionFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        var parameters = QueryText.PageParameters(page)
            .Concat(
            [
                ("projectCode", (object?)filter.ProjectCode),
                ("environmentCode", filter.EnvironmentCode),
                ("status", filter.Status),
                ("type", filter.Type),
            ])
            .ToArray();
        return api.GetAsync<PagedResult<ActionSummaryDto>>(QueryText.Build("deployment/actions", parameters), cancellationToken);
    }

    public Task<ActionDto> GetAsync(Guid actionId, CancellationToken cancellationToken = default)
        => api.GetAsync<ActionDto>($"deployment/actions/{actionId}", cancellationToken);

    public Task<ActionDto> DeployAsync(DeployRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, "deployment/actions/deploy", request, cancellationToken);

    public Task<ActionDto> RedeployAsync(Guid actionId, RedeployRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, $"deployment/actions/{actionId}/redeploy", request, cancellationToken);

    public Task<ActionDto> SendAsync(SendRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, "deployment/actions/send", request, cancellationToken);

    public Task<ActionDto> MarkAsDeployedAsync(MarkDeployedRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, "deployment/actions/mark-deployed", request, cancellationToken);

    public Task<ActionDto> RollbackAsync(Guid actionId, RollbackRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, $"deployment/actions/{actionId}/rollback", request, cancellationToken);

    public Task<ActionDto> ApproveAsync(Guid actionId, ApproveActionRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, $"deployment/actions/{actionId}/approve", request, cancellationToken);

    public Task<ActionDto> RejectAsync(Guid actionId, RejectActionRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, $"deployment/actions/{actionId}/reject", request, cancellationToken);

    public Task<ActionDto> CancelAsync(Guid actionId, CancellationToken cancellationToken = default)
        => api.SendAsync<ActionDto>(HttpMethod.Post, $"deployment/actions/{actionId}/cancel", null, cancellationToken);
}

internal sealed class HttpDeploymentLandscapeService(GpmApiClient api) : IDeploymentLandscapeService
{
    public Task<LandscapeDto> LandscapeAsync(CancellationToken cancellationToken = default)
        => api.GetAsync<LandscapeDto>("deployment/landscape", cancellationToken);

    public Task<DeploymentDashboardDto> DashboardAsync(CancellationToken cancellationToken = default)
        => api.GetAsync<DeploymentDashboardDto>("deployment/dashboard", cancellationToken);

    public async Task<IReadOnlyList<LocalOverrideDto>> LocalOverridesAsync(CancellationToken cancellationToken = default)
        => await api.GetAsync<List<LocalOverrideDto>>("deployment/local-overrides", cancellationToken);

    public Task RecordNotificationAsync(DeploymentNotificationRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync(HttpMethod.Post, "deployment/notifications", request, cancellationToken);
}

internal sealed class HttpDeploymentServiceHub(GpmApiClient api) : IDeploymentServiceHub
{
    public Task<ServiceHubDto> OverviewAsync(CancellationToken cancellationToken = default)
        => api.GetAsync<ServiceHubDto>("deployment/services", cancellationToken);

    public Task<ServiceDto> RegisterAsync(ServiceRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ServiceDto>(HttpMethod.Post, "deployment/services", request, cancellationToken);

    public Task<ServiceDto> UpdateAsync(Guid serviceId, ServiceRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ServiceDto>(HttpMethod.Put, $"deployment/services/{serviceId}", request, cancellationToken);

    public Task<ServiceDto> SetActiveAsync(Guid serviceId, bool isActive, CancellationToken cancellationToken = default)
        => api.SendAsync<ServiceDto>(HttpMethod.Post, $"deployment/services/{serviceId}/active", new { Active = isActive }, cancellationToken);

    public async Task<IReadOnlyList<ServiceDto>> CheckNowAsync(Guid? serviceId, CancellationToken cancellationToken = default)
        => await api.SendAsync<List<ServiceDto>>(
            HttpMethod.Post,
            QueryText.Build("deployment/services/check", ("id", serviceId)),
            null,
            cancellationToken);

    public Task<ServiceDriftDto> DriftAsync(Guid serviceId, CancellationToken cancellationToken = default)
        => api.GetAsync<ServiceDriftDto>($"deployment/services/{serviceId}/drift", cancellationToken);

    public async Task<IReadOnlyList<ServiceEventDto>> EventsAsync(Guid serviceId, int take, CancellationToken cancellationToken = default)
        => await api.GetAsync<List<ServiceEventDto>>($"deployment/services/{serviceId}/events?take={take}", cancellationToken);

    public Task<ServiceDto> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<ServiceDto>(HttpMethod.Post, "deployment/services/heartbeat", request, cancellationToken);

    public Task<PushResultDto> PushPackageAsync(PushRequest request, CancellationToken cancellationToken = default)
        => api.SendAsync<PushResultDto>(HttpMethod.Post, "deployment/services/push", request, cancellationToken);

    public Task<NodeInfoDto> NodeInfoAsync(CancellationToken cancellationToken = default)
        => api.GetAsync<NodeInfoDto>("deployment/node-info", cancellationToken);
}
