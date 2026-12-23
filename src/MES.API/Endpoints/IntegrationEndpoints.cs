using MES.Domain.Integration;
using MES.Integration;
using MES.Shared.Paging;

namespace MES.API.Endpoints;

/// <summary>A field mapping tried on a sample document.</summary>
internal sealed record MappingPreviewRequest(IReadOnlyList<FlowFieldRequest> Fields, string Sample);

/// <summary>ERP, PLM and external integration: connections, flows, the message log and the inbound door.</summary>
internal static class IntegrationEndpoints
{
    public static RouteGroupBuilder MapIntegrationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/integration");
        MapConnections(group.MapGroup("/connections").WithTags("Integration: connections"));
        MapFlows(group.MapGroup("/flows").WithTags("Integration: flows"));
        MapMessages(group.MapGroup("/messages").WithTags("Integration: messages"));
        MapInbound(group.MapGroup("/inbound").WithTags("Integration: inbound"));
        group
            .MapGet(
                "/summary",
                (IMessageService messageService, CancellationToken cancellationToken)
                    => messageService.SummaryAsync(cancellationToken))
            .WithTags("Integration: messages")
            .WithSummary("Counts of messages per status and direction, for the integration dashboard.");
        return api;
    }

    private static void MapConnections(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (IConnectionService connectionService, CancellationToken cancellationToken)
                => connectionService.ListAsync(cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IConnectionService connectionService, CancellationToken cancellationToken)
                => connectionService.GetAsync(id, cancellationToken));
        group
            .MapPost(
                "",
                async (ConnectionRequest request, IConnectionService connectionService, CancellationToken cancellationToken)
                    => Results.Created(string.Empty, await connectionService.CreateAsync(request, cancellationToken)))
            .WithSummary("Create a connection. The secret itself is never stored: name it and set it in the host configuration.");
        group.MapPut(
            "/{id:guid}",
            (Guid id, ConnectionRequest request, IConnectionService connectionService, CancellationToken cancellationToken)
                => connectionService.UpdateAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IConnectionService connectionService, CancellationToken cancellationToken)
                => connectionService.SetActiveAsync(id, request.Active, cancellationToken));
        group
            .MapPost(
                "/{id:guid}/test",
                (Guid id, IConnectionService connectionService, CancellationToken cancellationToken)
                    => connectionService.TestAsync(id, cancellationToken))
            .WithSummary("Call the base address with the credentials of the connection and report whether it answered.");
    }

    private static void MapFlows(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (Guid? connectionId, IFlowService flowService, CancellationToken cancellationToken)
                => flowService.ListAsync(connectionId, cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IFlowService flowService, CancellationToken cancellationToken)
                => flowService.GetAsync(id, cancellationToken));
        group.MapPost(
            "",
            async (FlowRequest request, IFlowService flowService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await flowService.CreateAsync(request, cancellationToken)));
        group.MapPut(
            "/{id:guid}",
            (Guid id, FlowRequest request, IFlowService flowService, CancellationToken cancellationToken)
                => flowService.UpdateAsync(id, request, cancellationToken));
        group.MapPost(
            "/{id:guid}/active",
            (Guid id, ActiveRequest request, IFlowService flowService, CancellationToken cancellationToken)
                => flowService.SetActiveAsync(id, request.Active, cancellationToken));
        group
            .MapPost(
                "/preview",
                (MappingPreviewRequest request, IFlowService flowService, CancellationToken cancellationToken)
                    => flowService.PreviewAsync(request.Fields, request.Sample, cancellationToken))
            .WithSummary("Try a field mapping on a sample document without saving anything.");
    }

    private static void MapMessages(RouteGroupBuilder group)
    {
        group.MapGet(
            "",
            (
                Guid? connectionId,
                IntegrationDirection? direction,
                IntegrationMessageStatus? status,
                IntegrationEntityType? entityType,
                string? businessKey,
                [AsParameters] PageQuery query,
                IMessageService messageService,
                CancellationToken cancellationToken)
            => messageService.ListAsync(
                query.ToRequest(),
                new MessageFilter(connectionId, direction, status, entityType, businessKey),
                cancellationToken));
        group.MapGet(
            "/{id:guid}",
            (Guid id, IMessageService messageService, CancellationToken cancellationToken)
                => messageService.GetAsync(id, cancellationToken));
        group
            .MapGet(
                "/archived",
                (string businessKey, IMessageService messageService, CancellationToken cancellationToken)
                    => messageService.ArchivedAsync(businessKey, cancellationToken))
            .WithSummary("Older messages of an order or material from the historical database (ODS).");
        group
            .MapPost(
                "/{id:guid}/retry",
                (Guid id, IMessageService messageService, CancellationToken cancellationToken)
                    => messageService.RetryAsync(id, cancellationToken))
            .WithSummary("Outbound: send again. Inbound: apply the stored document again, as the person who asks.");
        group
            .MapPost(
                "/deliver-now",
                (IMessageService messageService, CancellationToken cancellationToken)
                    => messageService.DeliverNowAsync(cancellationToken))
            .WithSummary("Send the outbound messages that are due now, without waiting for the sender's next round.");
        group.MapPost(
            "/{id:guid}/discard",
            (Guid id, DiscardMessageRequest request, IMessageService messageService, CancellationToken cancellationToken)
                => messageService.DiscardAsync(id, request, cancellationToken));
    }

    private static void MapInbound(RouteGroupBuilder group)
    {
        group
            .MapPost(
                "/{connectionCode}/{entityType}",
                async (
                    string connectionCode,
                    IntegrationEntityType entityType,
                    HttpRequest httpRequest,
                    IInboundService inboundService,
                    CancellationToken cancellationToken) =>
                {
                    using var bodyReader = new StreamReader(httpRequest.Body);
                    var document = await bodyReader.ReadToEndAsync(cancellationToken);
                    var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
                    var result = await inboundService.ReceiveAsync(
                        connectionCode,
                        entityType,
                        document,
                        idempotencyKey,
                        cancellationToken);
                    return result.Status == IntegrationMessageStatus.Succeeded
                        ? Results.Ok(result)
                        : Results.Json(result, statusCode: StatusCodes.Status422UnprocessableEntity);
                })
            .WithSummary("Send one JSON document (Material or ProductionOrder) into the MES. Use the Idempotency-Key header to make repeated deliveries safe.");
    }
}
