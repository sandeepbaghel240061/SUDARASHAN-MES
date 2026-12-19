using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Integration;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Integration;

public interface IFlowService
{
    Task<IReadOnlyList<FlowDto>> ListAsync(Guid? connectionId, CancellationToken cancellationToken = default);
    Task<FlowDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FlowDto> CreateAsync(FlowRequest request, CancellationToken cancellationToken = default);
    Task<FlowDto> UpdateAsync(Guid id, FlowRequest request, CancellationToken cancellationToken = default);
    Task<FlowDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tries a field mapping on a sample document without saving anything: shows the translated document and
    /// the problems (missing required fields, values of the wrong kind).
    /// </summary>
    Task<MappingPreviewDto> PreviewAsync(
        IReadOnlyList<FlowFieldRequest> fields,
        string sampleDocument,
        CancellationToken cancellationToken = default);
}

public sealed record MappingPreviewDto(bool IsValid, string? Result, IReadOnlyList<string> Errors);

/// <summary>Maintains the data flows (subscriptions and field mappings) of the connections.</summary>
internal sealed class FlowService(
    IntegrationData data,
    IAccessGuard guard,
    IAuditTrail audit) : IFlowService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<FlowDto>> ListAsync(Guid? connectionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var query = Db.IntegrationFlows.AsNoTracking().Include(flow => flow.Fields).AsQueryable();
        if (connectionId is { } selectedConnectionId)
        {
            query = query.Where(flow => flow.ConnectionId == selectedConnectionId);
        }
        var flows = await query
            .OrderBy(flow => flow.ConnectionId)
            .ThenBy(flow => flow.Direction)
            .ThenBy(flow => flow.EntityType)
            .ToListAsync(cancellationToken);
        var connectionCodes = await ConnectionCodesAsync(cancellationToken);
        return flows
            .Select(flow => IntegrationData.ToDto(flow, connectionCodes.GetValueOrDefault(flow.ConnectionId, "?")))
            .ToList();
    }

    public async Task<FlowDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        var flow = await data.FlowAsync(id, cancellationToken);
        var connectionCodes = await ConnectionCodesAsync(cancellationToken);
        return IntegrationData.ToDto(flow, connectionCodes.GetValueOrDefault(flow.ConnectionId, "?"));
    }

    public async Task<FlowDto> CreateAsync(FlowRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var connection = await data.ConnectionAsync(request.ConnectionId, cancellationToken);
        var flow = new IntegrationFlow(
            connection.Id,
            request.Name,
            request.Direction,
            request.EntityType,
            request.RelativeUrl,
            request.HttpMethod);
        flow.ReplaceFields(request.Fields.Select(ToDefinition));
        await ValidateAsync(flow, connection, cancellationToken);
        var alreadyExists = await Db.IntegrationFlows.AnyAsync(
            existing => existing.ConnectionId == connection.Id
                && existing.Direction == flow.Direction
                && existing.EntityType == flow.EntityType,
            cancellationToken);
        if (alreadyExists)
        {
            throw new ConflictException(
                $"Connection {connection.Code} already has a {flow.Direction} flow for {flow.EntityType}.");
        }
        Db.IntegrationFlows.Add(flow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationFlow),
            flow.Id.ToString(),
            $"Integration flow {flow.Direction} {flow.EntityType} created on connection {connection.Code}");
        await Db.SaveChangesAsync(cancellationToken);
        return IntegrationData.ToDto(flow, connection.Code);
    }

    public async Task<FlowDto> UpdateAsync(Guid id, FlowRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var flow = await data.FlowAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(flow, version);
        }
        if (request.Direction != flow.Direction || request.EntityType != flow.EntityType)
        {
            throw new ValidationFailedException(
                nameof(request.EntityType),
                "The direction and the kind of data of a flow cannot be changed; create a new flow instead.");
        }
        var connection = await data.ConnectionAsync(flow.ConnectionId, cancellationToken);
        flow.Update(request.Name, request.RelativeUrl, request.HttpMethod);
        flow.ReplaceFields(request.Fields.Select(ToDefinition));
        await ValidateAsync(flow, connection, cancellationToken);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationFlow),
            flow.Id.ToString(),
            $"Integration flow {flow.Direction} {flow.EntityType} of connection {connection.Code} changed");
        await Db.SaveChangesAsync(cancellationToken);
        return IntegrationData.ToDto(flow, connection.Code);
    }

    public async Task<FlowDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Manage, cancellationToken);
        var flow = await data.FlowAsync(id, cancellationToken);
        var connection = await data.ConnectionAsync(flow.ConnectionId, cancellationToken);
        if (active)
        {
            await ValidateAsync(flow, connection, cancellationToken);
            flow.Activate();
        }
        else
        {
            flow.Deactivate();
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(IntegrationFlow),
            flow.Id.ToString(),
            $"Integration flow {flow.Direction} {flow.EntityType} of connection {connection.Code} {(active ? "activated" : "deactivated")}");
        await Db.SaveChangesAsync(cancellationToken);
        return IntegrationData.ToDto(flow, connection.Code);
    }

    public async Task<MappingPreviewDto> PreviewAsync(
        IReadOnlyList<FlowFieldRequest> fields,
        string sampleDocument,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Integration.Read, cancellationToken);
        System.Text.Json.Nodes.JsonObject? sample;
        try
        {
            sample = System.Text.Json.Nodes.JsonNode.Parse(sampleDocument) as System.Text.Json.Nodes.JsonObject;
        }
        catch (System.Text.Json.JsonException exception)
        {
            return new MappingPreviewDto(false, null, [$"The sample is not valid JSON: {exception.Message}"]);
        }
        if (sample is null)
        {
            return new MappingPreviewDto(false, null, ["The sample must be a JSON object."]);
        }
        var definitions = fields.Select(ToDefinition).ToList();
        var mapping = FieldMapper.Map(sample, definitions);
        var indentedOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
        return new MappingPreviewDto(mapping.IsValid, mapping.Document.ToJsonString(indentedOptions), mapping.Errors);
    }

    private async Task ValidateAsync(IntegrationFlow flow, IntegrationConnection connection, CancellationToken cancellationToken)
    {
        if (flow.Direction == IntegrationDirection.Outbound)
        {
            if (connection.BaseUrl is null)
            {
                throw new ValidationFailedException(
                    nameof(FlowRequest.ConnectionId),
                    $"Connection {connection.Code} has no base URL, so nothing can be sent to it.");
            }
            if (flow.RelativeUrl is null)
            {
                throw new ValidationFailedException(
                    nameof(FlowRequest.RelativeUrl),
                    "An outbound flow needs the URL path to send to.");
            }
        }
        await Task.CompletedTask;
    }

    private async Task<Dictionary<Guid, string>> ConnectionCodesAsync(CancellationToken cancellationToken)
    {
        return await Db.IntegrationConnections
            .AsNoTracking()
            .ToDictionaryAsync(connection => connection.Id, connection => connection.Code, cancellationToken);
    }

    private static FieldDefinition ToDefinition(FlowFieldRequest field)
    {
        return new FieldDefinition(
            field.SourcePath,
            field.TargetField,
            field.Transform,
            field.IsRequired,
            field.DefaultValue,
            field.LookupTable);
    }
}
