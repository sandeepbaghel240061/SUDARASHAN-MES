using MES.Domain.Common;

namespace MES.Domain.Production;

/// <summary>
/// Remembers an action that a shop-floor terminal recorded while it was offline and replayed later. The client
/// generates the action id, so replaying the same action twice (after a lost answer) never posts it twice.
/// </summary>
public class OfflineActionRecord : TenantEntity
{
    private OfflineActionRecord() { }

    public OfflineActionRecord(Guid clientActionId, string kind, Guid operationId, string actor, DateTimeOffset occurredAtUtc, DateTimeOffset processedAtUtc, bool applied, string? message)
    {
        ClientActionId = clientActionId;
        Kind = Guard.Required(kind, "Kind", 30);
        OperationId = operationId;
        Actor = Guard.Required(actor, "Actor", 256);
        OccurredAtUtc = occurredAtUtc;
        ProcessedAtUtc = processedAtUtc;
        Applied = applied;
        Message = Guard.Optional(message, "Message", 1000);
    }

    public Guid ClientActionId { get; private set; }
    public string Kind { get; private set; } = default!;
    public Guid OperationId { get; private set; }
    public string Actor { get; private set; } = default!;
    /// <summary>When the operator did it at the terminal (the terminal clock).</summary>
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset ProcessedAtUtc { get; private set; }
    public bool Applied { get; private set; }
    public string? Message { get; private set; }
}
