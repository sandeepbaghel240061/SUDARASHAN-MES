using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Production;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Production;

public enum OfflineActionKind
{
    Start = 1,
    Pause = 2,
    Resume = 3,
    Confirm = 4,
    Complete = 5,
}

/// <summary>One action recorded at a terminal without a connection.</summary>
public sealed record OfflineAction(
    Guid ClientActionId,
    OfflineActionKind Kind,
    Guid OperationId,
    DateTimeOffset OccurredAtUtc,
    decimal GoodQuantity = 0,
    decimal ScrapQuantity = 0,
    decimal ReworkQuantity = 0,
    string? Comment = null,
    string? ReasonCode = null);

public sealed record OfflineSyncResult(Guid ClientActionId, string Status, string? Message);

/// <summary>Replays the actions of an offline terminal in order. Every action runs on its own: one rejected action does not stop the next.</summary>
public interface IOfflineSyncService
{
    Task<IReadOnlyList<OfflineSyncResult>> SyncAsync(IReadOnlyList<OfflineAction> actions, CancellationToken cancellationToken = default);
}

internal sealed class OfflineSyncService(
    IApplicationDbContext db,
    IShopFloorService shopFloor,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IOfflineSyncService
{
    private const int MaximumActionsPerSync = 200;

    public async Task<IReadOnlyList<OfflineSyncResult>> SyncAsync(IReadOnlyList<OfflineAction> actions, CancellationToken cancellationToken = default)
    {
        if (actions.Count > MaximumActionsPerSync)
        {
            throw new ValidationFailedException("actions", $"Send at most {MaximumActionsPerSync} actions at a time.");
        }
        var results = new List<OfflineSyncResult>();
        foreach (var action in actions.OrderBy(action => action.OccurredAtUtc))
        {
            results.Add(await ReplayAsync(action, cancellationToken));
        }
        return results;
    }

    private async Task<OfflineSyncResult> ReplayAsync(OfflineAction action, CancellationToken cancellationToken)
    {
        var earlier = await db.OfflineActions.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.ClientActionId == action.ClientActionId, cancellationToken);
        if (earlier is not null)
        {
            return new OfflineSyncResult(action.ClientActionId, "Duplicate", earlier.Message);
        }

        var applied = false;
        string? message = null;
        try
        {
            await ApplyAsync(action, cancellationToken);
            applied = true;
        }
        catch (Exception exception) when (exception is DomainException or ConflictException or ValidationFailedException or NotFoundException or ForbiddenException)
        {
            // Throw away what the failed action had already changed in memory, so only the record of the rejection is saved.
            db.DiscardUnsavedChanges();
            message = exception.Message;
        }

        db.OfflineActions.Add(new OfflineActionRecord(
            action.ClientActionId, action.Kind.ToString(), action.OperationId, guard.ActorName,
            action.OccurredAtUtc, clock.UtcNow, applied, message));
        audit.Record(
            AuditAction.BusinessEvent, nameof(OfflineActionRecord), action.ClientActionId.ToString(),
            $"Offline action {action.Kind} of operation {action.OperationId} recorded {action.OccurredAtUtc:u}: " + (applied ? "applied" : "rejected: " + message));
        await db.SaveChangesAsync(cancellationToken);
        return new OfflineSyncResult(action.ClientActionId, applied ? "Applied" : "Rejected", message);
    }

    private Task ApplyAsync(OfflineAction action, CancellationToken cancellationToken)
    {
        return action.Kind switch
        {
            OfflineActionKind.Start => shopFloor.StartAsync(action.OperationId, new StartRequest(), cancellationToken),
            OfflineActionKind.Pause => shopFloor.PauseAsync(action.OperationId, action.Comment, cancellationToken, action.ReasonCode),
            OfflineActionKind.Resume => shopFloor.ResumeAsync(action.OperationId, cancellationToken),
            OfflineActionKind.Confirm => shopFloor.ConfirmAsync(
                action.OperationId,
                new ConfirmRequest(action.GoodQuantity, action.ScrapQuantity, action.ReworkQuantity, Comment: action.Comment),
                cancellationToken),
            OfflineActionKind.Complete => shopFloor.CompleteOperationAsync(action.OperationId, cancellationToken),
            _ => throw new ValidationFailedException("kind", "Unknown action."),
        };
    }
}
