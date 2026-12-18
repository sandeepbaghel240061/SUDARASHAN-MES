using MES.Application.Abstractions;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Services;

namespace MES.API.Endpoints;

/// <summary>
/// The edge gateway protocol. Gateways do not sign in as users: every request carries the gateway key in the
/// X-Gateway-Key header. A valid key runs the request inside the gateway's tenant as actor "gateway:CODE".
/// </summary>
internal static class EdgeEndpoints
{
    public static IEndpointRouteBuilder MapEdgeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/edge")
            .AllowAnonymous()
            .WithTags("Edge gateway protocol")
            .AddEndpointFilter(AuthenticateGatewayAsync);

        group
            .MapGet(
                "/configuration",
                (HttpContext httpContext, IEdgeSyncService syncService, CancellationToken cancellationToken) =>
                {
                    var gateway = CurrentGateway(httpContext);
                    return syncService.GetConfigurationAsync(gateway.GatewayId, cancellationToken);
                })
            .WithSummary("The gateway's connections and tags (remote configuration).");
        group
            .MapPost(
                "/upload",
                (
                    HttpContext httpContext,
                    EdgeUpload upload,
                    IEdgeSyncService syncService,
                    CancellationToken cancellationToken) =>
                {
                    var gateway = CurrentGateway(httpContext);
                    return syncService.ProcessUploadAsync(gateway.GatewayId, upload, cancellationToken);
                })
            .WithSummary("Buffered values, connection states and write results. Returns write commands. Idempotent by batch id.");
        return app;
    }

    private static async ValueTask<object?> AuthenticateGatewayAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var key = httpContext.Request.Headers[EdgeProtocol.KeyHeader].ToString();
        var authenticator = httpContext.RequestServices.GetRequiredService<IEdgeGatewayAuthenticator>();
        var gateway = await authenticator.AuthenticateAsync(key, httpContext.RequestAborted);
        if (gateway is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: "Unknown or replaced gateway key, or the gateway is disabled.");
        }

        var tenantScope = httpContext.RequestServices.GetRequiredService<IBackgroundTenantScope>();
        tenantScope.Enter(gateway.TenantId, "gateway:" + gateway.Code);
        httpContext.Items[typeof(AuthenticatedGateway)] = gateway;
        return await next(context);
    }

    private static AuthenticatedGateway CurrentGateway(HttpContext httpContext)
    {
        return (AuthenticatedGateway)httpContext.Items[typeof(AuthenticatedGateway)]!;
    }
}
