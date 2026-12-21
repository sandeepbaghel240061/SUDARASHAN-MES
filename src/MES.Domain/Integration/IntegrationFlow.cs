using MES.Domain.Common;

namespace MES.Domain.Integration;

/// <summary>
/// One data flow of a connection: which business object moves in which direction, and how its fields are
/// translated between the external names and the MES names (see <see cref="IntegrationFlowField"/>).
/// An active outbound flow is the subscription that makes the MES send that kind of event; an inbound flow
/// describes how incoming data of that type is translated. Inbound data without a flow must already use MES names.
/// </summary>
public class IntegrationFlow : TenantEntity
{
    private readonly List<IntegrationFlowField> _fields = [];

    private IntegrationFlow() { }

    public IntegrationFlow(
        Guid connectionId,
        string name,
        IntegrationDirection direction,
        IntegrationEntityType entityType,
        string? relativeUrl,
        string httpMethod)
    {
        ConnectionId = connectionId;
        Direction = direction;
        EntityType = entityType;
        ValidateEntityDirection(direction, entityType);
        Update(name, relativeUrl, httpMethod);
    }

    public Guid ConnectionId { get; private set; }
    public string Name { get; private set; } = default!;
    public IntegrationDirection Direction { get; private set; }
    public IntegrationEntityType EntityType { get; private set; }

    /// <summary>Outbound only: path added to the base URL of the connection (for example /api/orders/status).</summary>
    public string? RelativeUrl { get; private set; }

    public string HttpMethod { get; private set; } = "POST";
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<IntegrationFlowField> Fields => _fields;

    public void Update(string name, string? relativeUrl, string httpMethod)
    {
        Name = Guard.Required(name, "Name");
        var method = (httpMethod ?? string.Empty).Trim().ToUpperInvariant();
        if (method is not ("POST" or "PUT" or "PATCH"))
        {
            throw new DomainException("The HTTP method must be POST, PUT or PATCH.");
        }
        HttpMethod = method;
        var path = Guard.Optional(relativeUrl, "URL path", 300);
        if (path is not null && (path.Contains("://", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)))
        {
            throw new DomainException("The URL path must be relative to the base URL of the connection.");
        }
        RelativeUrl = path;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    /// <summary>Replaces the whole field list. Target fields must be unique within the flow.</summary>
    public void ReplaceFields(IEnumerable<FieldDefinition> definitions)
    {
        var definitionList = definitions.ToList();
        var duplicateTarget = definitionList
            .GroupBy(definition => definition.TargetField.Trim(), StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateTarget is not null)
        {
            throw new DomainException($"The target field '{duplicateTarget.Key}' is mapped more than once.");
        }
        _fields.Clear();
        var sequence = 1;
        foreach (var definition in definitionList)
        {
            _fields.Add(new IntegrationFlowField(Id, sequence, definition));
            sequence++;
        }
    }

    private static void ValidateEntityDirection(IntegrationDirection direction, IntegrationEntityType entityType)
    {
        var isInboundType = entityType is IntegrationEntityType.Material or IntegrationEntityType.ProductionOrder;
        if (direction == IntegrationDirection.Inbound && !isInboundType)
        {
            throw new DomainException($"{entityType} cannot be received; it is an outbound event.");
        }
        if (direction == IntegrationDirection.Outbound && isInboundType)
        {
            throw new DomainException($"{entityType} cannot be sent; it is received from the external system.");
        }
    }
}

/// <summary>What one mapped field looks like (used to create and replace flow fields).</summary>
public sealed record FieldDefinition(
    string SourcePath,
    string TargetField,
    FieldTransform Transform,
    bool IsRequired,
    string? DefaultValue,
    string? LookupTable);

/// <summary>
/// Maps one value. For an inbound flow the source is the path in the external document (dots go into objects, for
/// example "header.matnr") and the target is the MES field. For an outbound flow it is the other way around.
/// </summary>
public class IntegrationFlowField : Entity
{
    private IntegrationFlowField() { }

    internal IntegrationFlowField(Guid flowId, int sequence, FieldDefinition definition)
    {
        FlowId = flowId;
        Sequence = sequence;
        SourcePath = Guard.Required(definition.SourcePath, "Source field", 200);
        TargetField = Guard.Required(definition.TargetField, "Target field", 200);
        Transform = definition.Transform;
        IsRequired = definition.IsRequired;
        DefaultValue = Guard.Optional(definition.DefaultValue, "Default value", 500);
        LookupTable = Guard.Optional(definition.LookupTable, "Lookup table", 2000);
        if (Transform == FieldTransform.Lookup && LookupTable is null)
        {
            throw new DomainException($"Field '{TargetField}' uses a lookup but has no lookup table.");
        }
    }

    public Guid FlowId { get; private set; }
    public int Sequence { get; private set; }
    public string SourcePath { get; private set; } = default!;
    public string TargetField { get; private set; } = default!;
    public FieldTransform Transform { get; private set; }
    public bool IsRequired { get; private set; }
    public string? DefaultValue { get; private set; }

    /// <summary>Pairs like "PCS=EA;KG=KGM" (separated by semicolons or new lines).</summary>
    public string? LookupTable { get; private set; }

    public FieldDefinition ToDefinition()
    {
        return new FieldDefinition(SourcePath, TargetField, Transform, IsRequired, DefaultValue, LookupTable);
    }
}
