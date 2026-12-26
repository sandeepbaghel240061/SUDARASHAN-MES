using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Production;

namespace MES.Web.Services;

/// <summary>
/// Data and sync endpoints of the offline terminal page (/offline/terminal.html). The page keeps a copy of the
/// dispatch list and queues the operator's actions while the network is down; it replays them here when the
/// connection is back. Signed-in users only; a custom header keeps other websites from calling these endpoints.
/// </summary>
internal static class OfflineTerminalEndpoints
{
    public const string RequiredHeader = "X-Mes-Offline";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static void MapOfflineTerminal(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/offline/api").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            if (!context.HttpContext.Request.Headers.ContainsKey(RequiredHeader))
            {
                return Results.BadRequest(new { error = $"The {RequiredHeader} header is required." });
            }
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        group.MapGet("/work-centers", async (IShopFloorService shopFloor, CancellationToken cancellationToken) =>
            Results.Json(
                (await shopFloor.WorkCentersAsync(null, cancellationToken)).Select(workCenter => new { workCenter.Id, workCenter.Code, workCenter.Name }),
                JsonOptions));
        group.MapGet("/dispatch/{workCenterId:guid}", async (Guid workCenterId, IShopFloorService shopFloor, CancellationToken cancellationToken) =>
            Results.Json(
                (await shopFloor.DispatchListAsync(workCenterId, false, cancellationToken)).Select(job => new
                {
                    job.OperationId,
                    job.OrderNumber,
                    job.ProductCode,
                    job.ProductName,
                    job.OperationNumber,
                    job.OperationName,
                    Status = job.Status.ToString(),
                    job.OrderQuantity,
                    job.GoodQuantity,
                    job.UomCode,
                    job.DocumentCode,
                }),
                JsonOptions));
        group.MapPost("/sync", async (HttpRequest request, IOfflineSyncService offlineSync, CancellationToken cancellationToken) =>
        {
            var batch = await request.ReadFromJsonAsync<OfflineActionBatch>(JsonOptions, cancellationToken);
            if (batch?.Actions is null)
            {
                return Results.BadRequest(new { error = "Send {\"actions\": [...]}." });
            }
            return Results.Json(await offlineSync.SyncAsync(batch.Actions, cancellationToken), JsonOptions);
        });
    }
}

internal sealed record OfflineActionBatch(IReadOnlyList<OfflineAction> Actions);
