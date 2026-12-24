using MES.Deployment;
using MES.Domain.Deployment;

namespace MES.API.Endpoints;

/// <summary>Global Process Manager: environments, projects, packages, deployments, rollback and the global deployment view.</summary>
internal static class DeploymentEndpoints
{
    public static RouteGroupBuilder MapDeploymentEndpoints(this RouteGroupBuilder api)
    {
        var deployment = api.MapGroup("/deployment");
        MapEnvironments(deployment.MapGroup("/environments").WithTags("GPM: environments"));
        MapProjects(deployment.MapGroup("/projects").WithTags("GPM: projects"));
        MapPackages(deployment.MapGroup("/packages").WithTags("GPM: packages"));
        MapActions(deployment.MapGroup("/actions").WithTags("GPM: actions"));
        MapServices(deployment.MapGroup("/services").WithTags("GPM: service hub"));
        MapGlobalView(deployment.WithTags("GPM: global view"));
        return api;
    }

    private static void MapEnvironments(RouteGroupBuilder environments)
    {
        environments.MapGet("", (IDeploymentEnvironmentService service, CancellationToken cancellationToken) => service.ListAsync(cancellationToken));
        environments.MapPost(
            "",
            async (EnvironmentRequest request, IDeploymentEnvironmentService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.CreateAsync(request, cancellationToken)));
        environments.MapPut(
            "/{id:guid}",
            (Guid id, EnvironmentRequest request, IDeploymentEnvironmentService service, CancellationToken cancellationToken)
                => service.UpdateAsync(id, request, cancellationToken));
        environments.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IDeploymentEnvironmentService service, CancellationToken cancellationToken)
                => service.SetActiveAsync(id, request.Active, cancellationToken));
    }

    private static void MapProjects(RouteGroupBuilder projects)
    {
        projects.MapGet("", (string? search, IDeploymentProjectService service, CancellationToken cancellationToken) => service.ListAsync(search, cancellationToken));
        projects.MapGet("/{id:guid}", (Guid id, IDeploymentProjectService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        projects.MapPost(
            "",
            async (ProjectRequest request, IDeploymentProjectService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.CreateAsync(request, cancellationToken)));
        projects.MapPut(
            "/{id:guid}",
            (Guid id, ProjectRequest request, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.UpdateAsync(id, request, cancellationToken));
        projects.MapGet(
            "/items",
            (DeploymentItemKind? kind, string? search, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.SearchItemsAsync(kind, search, cancellationToken))
            .WithSummary("Items that can be added to a project (released processes, business rules).");
        projects.MapPost(
            "/{id:guid}/items",
            (Guid id, AddProjectItemRequest request, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.AddItemAsync(id, request, cancellationToken))
            .WithSummary("Add an item; the items it needs are added automatically.");
        projects.MapDelete(
            "/{id:guid}/items/{itemId:guid}",
            (Guid id, Guid itemId, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.RemoveItemAsync(id, itemId, cancellationToken));
        projects.MapPost(
            "/{id:guid}/items/{itemId:guid}/ignore",
            (Guid id, Guid itemId, ActiveRequest request, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.SetItemIgnoredAsync(id, itemId, request.Active, cancellationToken))
            .WithSummary("Leave an item out of packages (active = true) or take it back in (false).");
        projects.MapPost(
            "/{id:guid}/requirements",
            (Guid id, RequiredProjectRequest request, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.AddRequiredProjectAsync(id, request, cancellationToken));
        projects.MapDelete(
            "/{id:guid}/requirements/{projectCode}",
            (Guid id, string projectCode, IDeploymentProjectService service, CancellationToken cancellationToken)
                => service.RemoveRequiredProjectAsync(id, projectCode, cancellationToken));
        projects.MapGet(
            "/{id:guid}/changes",
            (Guid id, IDeploymentProjectService service, CancellationToken cancellationToken) => service.DetectChangesAsync(id, cancellationToken))
            .WithSummary("Detect changes: which items are new, changed, unchanged or missing since the last package.");
    }

    private static void MapPackages(RouteGroupBuilder packages)
    {
        packages.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, string? projectCode, PackageOrigin? origin, IDeploymentPackageService service, CancellationToken cancellationToken)
                => service.ListAsync(new PackageFilter(projectCode, origin), pageQuery.ToRequest(), cancellationToken));
        packages.MapGet("/{id:guid}", (Guid id, IDeploymentPackageService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        packages.MapPost(
            "/generate",
            async (GeneratePackageRequest request, IDeploymentPackageService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.GenerateAsync(request, cancellationToken)));
        packages.MapGet(
            "/{id:guid}/file",
            (Guid id, IDeploymentPackageService service, CancellationToken cancellationToken) => service.ExportAsync(id, cancellationToken))
            .WithSummary("The package as a file (content and checksum) to save or load on another system.");
        packages.MapPost(
            "/load",
            (PackageFile file, IDeploymentPackageService service, CancellationToken cancellationToken) => service.LoadAsync(file, cancellationToken))
            .WithSummary("Load a package file into the package repository.");
        packages.MapPost(
            "/receive",
            async (PackageFile file, IDeploymentPackageService service, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await service.ReceiveAsync(file, cancellationToken)))
            .WithSummary("Take in a package that another system sent.");
        packages.MapGet(
            "/{id:guid}/compare",
            (Guid id, IDeploymentPackageService service, CancellationToken cancellationToken) => service.CompareAsync(id, cancellationToken))
            .WithSummary("How each item of the package differs from what this system has now.");
    }

    private static void MapActions(RouteGroupBuilder actions)
    {
        actions.MapGet(
            "",
            ([AsParameters] PageQuery pageQuery, string? projectCode, string? environmentCode, DeploymentActionStatus? status, DeploymentActionType? type, IDeploymentActionService service, CancellationToken cancellationToken)
                => service.ListAsync(new ActionFilter(projectCode, environmentCode, status, type), pageQuery.ToRequest(), cancellationToken));
        actions.MapGet("/{id:guid}", (Guid id, IDeploymentActionService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        actions.MapPost("/deploy", (DeployRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.DeployAsync(request, cancellationToken));
        actions.MapPost(
            "/{id:guid}/redeploy",
            (Guid id, RedeployRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.RedeployAsync(id, request, cancellationToken));
        actions.MapPost("/send", (SendRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.SendAsync(request, cancellationToken));
        actions.MapPost(
            "/mark-deployed",
            (MarkDeployedRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.MarkAsDeployedAsync(request, cancellationToken));
        actions.MapPost(
            "/{id:guid}/rollback",
            (Guid id, RollbackRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.RollbackAsync(id, request, cancellationToken));
        actions.MapPost(
            "/{id:guid}/approve",
            (Guid id, ApproveActionRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.ApproveAsync(id, request, cancellationToken));
        actions.MapPost(
            "/{id:guid}/reject",
            (Guid id, RejectActionRequest request, IDeploymentActionService service, CancellationToken cancellationToken) => service.RejectAsync(id, request, cancellationToken));
        actions.MapPost(
            "/{id:guid}/cancel",
            (Guid id, IDeploymentActionService service, CancellationToken cancellationToken) => service.CancelAsync(id, cancellationToken));
    }

    private static void MapServices(RouteGroupBuilder services)
    {
        services.MapGet("", (IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.OverviewAsync(cancellationToken))
            .WithSummary("Every registered service with health, version and sync status, plus the latest events.");
        services.MapPost(
            "",
            async (ServiceRequest request, IDeploymentServiceHub hub, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await hub.RegisterAsync(request, cancellationToken)));
        services.MapPut(
            "/{id:guid}",
            (Guid id, ServiceRequest request, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.UpdateAsync(id, request, cancellationToken));
        services.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.SetActiveAsync(id, request.Active, cancellationToken));
        services.MapPost(
            "/check",
            (Guid? id, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.CheckNowAsync(id, cancellationToken))
            .WithSummary("Check the health of one service (id) or of every active service now.");
        services.MapGet("/{id:guid}/drift", (Guid id, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.DriftAsync(id, cancellationToken))
            .WithSummary("Builds the service reports compared with the builds the hub expects it to hold.");
        services.MapGet("/{id:guid}/events", (Guid id, int? take, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.EventsAsync(id, take ?? 50, cancellationToken));
        services.MapPost("/heartbeat", (HeartbeatRequest request, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.HeartbeatAsync(request, cancellationToken))
            .WithSummary("A service reports in with its version and the builds it holds.");
        services.MapPost("/push", (PushRequest request, IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.PushPackageAsync(request, cancellationToken))
            .WithSummary("Send a package to every registered service that holds packages, optionally deploying it there.");
    }

    private static void MapGlobalView(RouteGroupBuilder deployment)
    {
        deployment.MapGet("/node-info", (IDeploymentServiceHub hub, CancellationToken cancellationToken) => hub.NodeInfoAsync(cancellationToken))
            .WithSummary("Version and held builds of this installation; the hub of another site reads it.");
        deployment.MapGet("/landscape", (IDeploymentLandscapeService service, CancellationToken cancellationToken) => service.LandscapeAsync(cancellationToken));
        deployment.MapGet("/dashboard", (IDeploymentLandscapeService service, CancellationToken cancellationToken) => service.DashboardAsync(cancellationToken));
        deployment.MapGet("/local-overrides", (IDeploymentLandscapeService service, CancellationToken cancellationToken) => service.LocalOverridesAsync(cancellationToken));
        deployment.MapPost(
            "/notifications",
            async (DeploymentNotificationRequest request, IDeploymentLandscapeService service, CancellationToken cancellationToken) =>
            {
                await service.RecordNotificationAsync(request, cancellationToken);
                return Results.NoContent();
            })
            .WithSummary("A monitored installation reports that it deployed a package.");
    }
}
