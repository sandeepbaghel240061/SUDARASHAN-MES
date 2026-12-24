using System.Text.Json;
using MES.Domain.Production;

namespace MES.Production;

// ---- Release readiness -------------------------------------------------------------------------

/// <summary>How serious a finding of the release readiness check is.</summary>
public enum ReadinessSeverity
{
    /// <summary>Good to know (for example a newer routing revision exists); never stops a release.</summary>
    Information = 1,
    /// <summary>Probably a problem (for example not enough stock); stops a release only when material availability is required.</summary>
    Warning = 2,
    /// <summary>The work cannot run (for example equipment is down); stops a release unless a supervisor overrides it with a reason.</summary>
    Blocking = 3,
}

/// <summary>One finding of the readiness check of an order.</summary>
public sealed record OrderReadinessItemDto(
    string Category,
    ReadinessSeverity Severity,
    string Message,
    int? OperationNumber = null,
    string? MaterialCode = null);

/// <summary>Everything that was checked before the order is released to the shop floor.</summary>
public sealed record OrderReadinessDto(
    Guid OrderId,
    string OrderNumber,
    bool CanRelease,
    int BlockingCount,
    int WarningCount,
    IReadOnlyList<OrderReadinessItemDto> Items,
    DateTimeOffset CheckedAtUtc);

/// <summary>
/// Release options. <see cref="OverrideReason"/> releases the order although blocking findings exist (supervisor
/// right); <see cref="RequireMaterialAvailability"/> turns material shortages into blocking findings.
/// </summary>
public sealed record ReleaseOrderRequest(
    string? OverrideReason = null,
    bool RequireMaterialAvailability = false);

// ---- Planning actions --------------------------------------------------------------------------

public sealed record ReopenOrderRequest(string? Reason);

public sealed record PriorityRequest(int Priority);

public sealed record RescheduleOrderRequest(
    DateTimeOffset? PlannedStart,
    DateTimeOffset? DueDate,
    string? Reason = null);

// ---- Bulk actions ------------------------------------------------------------------------------

public enum BulkOrderAction
{
    Release = 1,
    Hold = 2,
    Resume = 3,
    Cancel = 4,
    SetPriority = 5,
}

public sealed record BulkOrderActionRequest(
    IReadOnlyList<Guid> OrderIds,
    BulkOrderAction Action,
    string? Reason = null,
    string? ReasonCode = null,
    int? Priority = null,
    string? OverrideReason = null,
    bool RequireMaterialAvailability = false);

public sealed record BulkOrderItemResultDto(Guid OrderId, string? OrderNumber, bool Succeeded, string Message);

public sealed record BulkOrderResultDto(
    int SucceededCount,
    int FailedCount,
    IReadOnlyList<BulkOrderItemResultDto> Results);

// ---- Archive -----------------------------------------------------------------------------------

public sealed record ArchivedOrderSummaryDto(
    Guid Id,
    string Number,
    string Type,
    string Status,
    string ProductCode,
    string ProductName,
    string PlantCode,
    decimal Quantity,
    decimal GoodQuantity,
    decimal ScrapQuantity,
    string? ExternalReference,
    string? BatchNumber,
    int Priority,
    DateTimeOffset? DueDate,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    DateTimeOffset FinishedAtUtc);

/// <summary>An archived order: the summary and the complete order as it was when it was archived.</summary>
public sealed record ArchivedOrderDto(ArchivedOrderSummaryDto Summary, JsonElement Order);

public sealed record ArchiveRunRequest(int? OlderThanDays = null);

public sealed record ArchiveRunResultDto(bool ArchiveConfigured, int ArchivedCount, int FailedCount);
