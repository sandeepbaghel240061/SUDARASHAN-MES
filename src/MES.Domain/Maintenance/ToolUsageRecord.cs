using MES.Domain.Common;

namespace MES.Domain.Maintenance;

/// <summary>
/// One counted use of a tool: the production report that used it and the quantity. Written once, never changed.
/// High volume: records older than the live retention period move to the historical database (ODS); the tool keeps
/// its counters.
/// </summary>
public class ToolUsageRecord : Entity, ITenantScoped
{
    private ToolUsageRecord() { }

    public ToolUsageRecord(
        Guid toolId,
        decimal quantity,
        decimal usageCountAfter,
        Guid? productionOrderId,
        string? orderNumber,
        Guid? orderOperationId,
        int? operationNumber,
        Guid? machineId,
        Guid? operatorId,
        DateTimeOffset recordedAtUtc,
        string recordedBy)
    {
        ToolId = toolId;
        Quantity = quantity;
        UsageCountAfter = usageCountAfter;
        ProductionOrderId = productionOrderId;
        OrderNumber = Guard.Optional(orderNumber, "Order number", 50);
        OrderOperationId = orderOperationId;
        OperationNumber = operationNumber;
        MachineId = machineId;
        OperatorId = operatorId;
        RecordedAtUtc = recordedAtUtc;
        RecordedBy = Guard.Required(recordedBy, "Recorded by", 256);
    }

    public Guid TenantId { get; set; }
    public Guid ToolId { get; private set; }
    public decimal Quantity { get; private set; }
    /// <summary>The tool's usage since its last regrind after this use.</summary>
    public decimal UsageCountAfter { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public string? OrderNumber { get; private set; }
    public Guid? OrderOperationId { get; private set; }
    public int? OperationNumber { get; private set; }
    public Guid? MachineId { get; private set; }
    public Guid? OperatorId { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = default!;
}
