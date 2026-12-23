using MES.Domain.Common;
using MES.Domain.Machines;

namespace MES.Domain.ReasonCodes;

/// <summary>
/// One time a reason was recorded in any module: a scrap report, a hold, a machine stop, a blocked lot, a
/// nonconformance. This is the shared fact table for Pareto analysis across modules and the link between a reason
/// and the quality case it raised. The code, name and category are copied, so history stays readable after the
/// catalog changes. Old rows move to the historical database (ODS).
/// </summary>
public class ReasonCodeUsage : Entity, ITenantScoped, IRuntimeRecord
{
    private ReasonCodeUsage() { }

    public ReasonCodeUsage(
        ReasonCode reasonCode,
        ReasonContext context,
        DateTimeOffset occurredAtUtc,
        string recordedBy)
    {
        ReasonCodeId = reasonCode.Id;
        Code = reasonCode.Code;
        Name = reasonCode.Name;
        Category = reasonCode.Category;
        ParentCode = null;
        Context = context;
        OccurredAtUtc = occurredAtUtc;
        RecordedBy = Guard.Required(recordedBy, "Recorded by", 256);
    }

    public Guid TenantId { get; set; }
    public Guid ReasonCodeId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public ReasonCategory Category { get; private set; }

    /// <summary>The code of the parent reason (the group), copied for grouping in reports.</summary>
    public string? ParentCode { get; private set; }

    public ReasonContext Context { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = default!;
    public string? Comment { get; private set; }

    /// <summary>Scrap, rework or affected quantity of the event, when it has one.</summary>
    public decimal? Quantity { get; private set; }

    /// <summary>Length of a machine stop in minutes, when the event has one.</summary>
    public decimal? Minutes { get; private set; }

    public Guid? PlantId { get; private set; }
    public Guid? MaterialId { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public Guid? ProductionOrderId { get; private set; }
    public Guid? OrderOperationId { get; private set; }
    public Guid? MachineId { get; private set; }
    public Guid? MaintenanceWorkOrderId { get; private set; }

    /// <summary>The nonconformance raised from this reason, or the one it was recorded on.</summary>
    public Guid? NonconformanceId { get; private set; }

    /// <summary>Kind and id of the record the reason belongs to (for example "ProductionConfirmation"); with the id it makes an import safe to repeat.</summary>
    public string? SourceType { get; private set; }
    public Guid? SourceId { get; private set; }

    public void SetEventFacts(ReasonEventFacts facts)
    {
        Comment = Guard.Optional(facts.Comment, "Comment", 500);
        Quantity = facts.Quantity;
        Minutes = facts.Minutes;
        PlantId = facts.PlantId;
        MaterialId = facts.MaterialId;
        MaterialLotId = facts.MaterialLotId;
        ProductionOrderId = facts.ProductionOrderId;
        OrderOperationId = facts.OrderOperationId;
        MachineId = facts.MachineId;
        MaintenanceWorkOrderId = facts.MaintenanceWorkOrderId;
        NonconformanceId = facts.NonconformanceId;
        SourceType = Guard.Optional(facts.SourceType, "Source type", 50);
        SourceId = facts.SourceId;
    }

    public void SetParentCode(string? parentCode)
    {
        ParentCode = parentCode;
    }

    public void LinkNonconformance(Guid nonconformanceId)
    {
        NonconformanceId = nonconformanceId;
    }
}

/// <summary>What is known about the event a reason belongs to.</summary>
public sealed record ReasonEventFacts(
    string? Comment = null,
    decimal? Quantity = null,
    decimal? Minutes = null,
    Guid? PlantId = null,
    Guid? MaterialId = null,
    Guid? MaterialLotId = null,
    Guid? ProductionOrderId = null,
    Guid? OrderOperationId = null,
    Guid? MachineId = null,
    Guid? MaintenanceWorkOrderId = null,
    Guid? NonconformanceId = null,
    string? SourceType = null,
    Guid? SourceId = null);
