using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Wms;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using MES.Warehouse;
using Microsoft.EntityFrameworkCore;

namespace MES.Wms;

public interface IWarehouseCountService
{
    Task<CountSessionDto> CreateAsync(CreateCountRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<CountSessionSummaryDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<CountSessionDto> GetAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<CountSessionDto> RecordCountAsync(Guid sessionId, Guid lineId, RecordCountRequest request, CancellationToken cancellationToken = default);
    Task<CountSessionDto> AddLineAsync(Guid sessionId, AddCountLineRequest request, CancellationToken cancellationToken = default);
    Task<CountSessionDto> SubmitAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<CountSessionDto> ReopenAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<CountPostResultDto> PostAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<CountSessionDto> CancelAsync(Guid sessionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Cycle counting: a snapshot of the stock of a warehouse or location is taken, workers count (blind by default, so
/// they do not see the book quantity), the review shows the differences, and an approver posts them as adjustments.
/// A second person has to approve: whoever counted a line cannot post the count.
/// </summary>
internal sealed class WarehouseCountService(
    IApplicationDbContext db,
    IInventoryService inventoryService,
    WmsLookup lookup,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IWarehouseCountService
{
    public async Task<CountSessionDto> CreateAsync(CreateCountRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        if (request.WarehouseId is null && request.StorageLocationId is null)
        {
            throw new ValidationFailedException("warehouseId", "Choose a warehouse or a storage location to count.");
        }

        var balanceQuery = db.StockBalances.AsNoTracking().Where(balance => balance.PlantId == request.PlantId && balance.Quantity > 0);
        if (request.StorageLocationId is { } storageLocationId)
        {
            balanceQuery = balanceQuery.Where(balance => balance.StorageLocationId == storageLocationId);
        }
        else if (request.WarehouseId is { } warehouseId)
        {
            balanceQuery = balanceQuery.Where(balance => balance.WarehouseId == warehouseId);
        }
        var balances = await balanceQuery.ToListAsync(cancellationToken);
        var materials = await lookup.MaterialsAsync(balances.Select(balance => balance.MaterialId), cancellationToken);

        // Serial-controlled materials are not counted by quantity; their serial numbers are checked one by one.
        var countableBalances = balances.Where(balance => !materials[balance.MaterialId].IsSerialControlled).ToList();
        if (countableBalances.Count == 0)
        {
            throw new ConflictException("There is no stock to count in the chosen area.");
        }

        var session = new CountSession(
            lookup.NewNumber("CNT"),
            request.PlantId,
            request.WarehouseId,
            request.StorageLocationId,
            request.IsBlind,
            request.TolerancePercent);
        db.CountSessions.Add(session);
        foreach (var balance in countableBalances)
        {
            db.CountLines.Add(new CountLine(session.Id, balance.MaterialId, balance.LotId, balance.StorageLocationId, balance.Quantity));
        }
        audit.Record(AuditAction.BusinessEvent, nameof(CountSession), session.Id.ToString(), $"Count {session.SessionNumber} started with {countableBalances.Count} lines");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(session.Id, cancellationToken);
    }

    public async Task<PagedResult<CountSessionSummaryDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var sessions = db.CountSessions.AsNoTracking();
        var total = await sessions.CountAsync(cancellationToken);
        var pageOfSessions = await sessions.OrderByDescending(session => session.CreatedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        var summaries = new List<CountSessionSummaryDto>();
        foreach (var session in pageOfSessions)
        {
            var lines = await db.CountLines.AsNoTracking().Where(line => line.SessionId == session.Id).ToListAsync(cancellationToken);
            summaries.Add(ToSummary(session, lines));
        }
        return new PagedResult<CountSessionSummaryDto>(summaries, total, page.SafePage, page.SafePageSize);
    }

    public async Task<CountSessionDto> GetAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Read, cancellationToken);
        var session = await db.CountSessions.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(CountSession), sessionId);
        var lines = await db.CountLines.AsNoTracking().Where(line => line.SessionId == sessionId).ToListAsync(cancellationToken);
        var canSeeBookQuantity = !session.IsBlind
                                 || session.Status != CountSessionStatus.Counting
                                 || await guard.HasAsync(Permissions.Wms.ApproveCount, cancellationToken);
        var materials = await lookup.MaterialsAsync(lines.Select(line => line.MaterialId), cancellationToken);
        var locations = await lookup.LocationsAsync(lines.Select(line => line.StorageLocationId), cancellationToken);
        var lotNumbers = await lookup.LotNumbersAsync(lines.Select(line => line.LotId), cancellationToken);
        var lineDtos = lines
            .OrderBy(line => locations.GetValueOrDefault(line.StorageLocationId)?.Code)
            .ThenBy(line => materials[line.MaterialId].Code)
            .Select(line => new CountLineDto(
                line.Id,
                line.MaterialId,
                materials[line.MaterialId].Code,
                materials[line.MaterialId].Name,
                line.LotId,
                line.LotId is { } lotId ? lotNumbers.GetValueOrDefault(lotId) : null,
                line.StorageLocationId,
                locations.GetValueOrDefault(line.StorageLocationId)?.Code ?? "?",
                materials[line.MaterialId].UomCode,
                canSeeBookQuantity ? line.BookQuantity : null,
                line.CountedQuantity,
                canSeeBookQuantity ? line.Difference : null,
                canSeeBookQuantity && line.ExceedsTolerance(session.TolerancePercent),
                line.CountAttempts,
                line.CountedBy,
                line.IsPosted))
            .ToList();
        return new CountSessionDto(ToSummary(session, lines), lineDtos);
    }

    public async Task<CountSessionDto> RecordCountAsync(Guid sessionId, Guid lineId, RecordCountRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        session.EnsureCounting();
        var line = await db.CountLines.FirstOrDefaultAsync(existing => existing.Id == lineId && existing.SessionId == sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(CountLine), lineId);
        line.RecordCount(request.CountedQuantity, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(sessionId, cancellationToken);
    }

    /// <summary>Adds an item the counter found where the book says there is none (book quantity 0).</summary>
    public async Task<CountSessionDto> AddLineAsync(Guid sessionId, AddCountLineRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        session.EnsureCounting();
        var material = await lookup.MaterialAsync(request.MaterialId, cancellationToken);
        if (material.IsSerialControlled)
        {
            throw new ValidationFailedException("materialId", $"Material {material.Code} is serial-controlled and cannot be counted by quantity.");
        }
        await lookup.LocationAsync(request.StorageLocationId, "storageLocationId", cancellationToken);
        var alreadyThere = await db.CountLines.AnyAsync(
            line => line.SessionId == sessionId && line.MaterialId == request.MaterialId && line.LotId == request.LotId && line.StorageLocationId == request.StorageLocationId,
            cancellationToken);
        if (alreadyThere)
        {
            throw new ConflictException("This item is already in the count.");
        }
        var currentQuantity = (await db.StockBalances.AsNoTracking()
                .Where(balance => balance.MaterialId == request.MaterialId && balance.LotId == request.LotId && balance.StorageLocationId == request.StorageLocationId)
                .Select(balance => balance.Quantity)
                .ToListAsync(cancellationToken))
            .Sum();
        db.CountLines.Add(new CountLine(sessionId, request.MaterialId, request.LotId, request.StorageLocationId, currentQuantity));
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(sessionId, cancellationToken);
    }

    public async Task<CountSessionDto> SubmitAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Operate, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var anyCounted = await db.CountLines.AnyAsync(line => line.SessionId == sessionId && line.CountedQuantity != null, cancellationToken);
        if (!anyCounted)
        {
            throw new ConflictException("Nothing has been counted yet.");
        }
        session.SubmitForReview();
        audit.Record(AuditAction.BusinessEvent, nameof(CountSession), session.Id.ToString(), $"Count {session.SessionNumber} submitted for review");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(sessionId, cancellationToken);
    }

    public async Task<CountSessionDto> ReopenAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.ApproveCount, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        session.ReopenCounting();
        audit.Record(AuditAction.BusinessEvent, nameof(CountSession), session.Id.ToString(), $"Count {session.SessionNumber} sent back for recount");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(sessionId, cancellationToken);
    }

    public async Task<CountPostResultDto> PostAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.ApproveCount, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        var approver = guard.ActorName;
        var lines = await db.CountLines.Where(line => line.SessionId == sessionId).ToListAsync(cancellationToken);
        if (lines.Any(line => line.CountedBy is not null && string.Equals(line.CountedBy, approver, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException("The count must be approved by someone who did not count any of its lines.");
        }

        var adjustmentsPosted = 0;
        foreach (var line in lines.Where(line => line.CountedQuantity is not null && !line.IsPosted))
        {
            var difference = line.CountedQuantity!.Value - line.BookQuantity;
            // The count sets the quantity found. If the stock moved since the snapshot, the adjustment is made
            // against the quantity now in the system; when it equals the counted one nothing is posted.
            var movement = await inventoryService.CountAsync(
                new StockCountRequest(
                    line.MaterialId,
                    line.LotId,
                    line.StorageLocationId,
                    line.CountedQuantity.Value,
                    $"Cycle count {session.SessionNumber}" + (difference == 0 ? "" : $" (difference {difference:+0.######;-0.######})"),
                    session.SessionNumber),
                cancellationToken);
            if (movement is not null)
            {
                adjustmentsPosted += 1;
            }
            line.MarkPosted();
        }
        session.MarkPosted(approver, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(CountSession), session.Id.ToString(), $"Count {session.SessionNumber} posted, {adjustmentsPosted} adjustments");
        await db.SaveChangesAsync(cancellationToken);
        var summary = (await GetAsync(sessionId, cancellationToken)).Summary;
        return new CountPostResultDto(summary, adjustmentsPosted);
    }

    public async Task<CountSessionDto> CancelAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Wms.Manage, cancellationToken);
        var session = await LoadSessionAsync(sessionId, cancellationToken);
        session.Cancel();
        audit.Record(AuditAction.BusinessEvent, nameof(CountSession), session.Id.ToString(), $"Count {session.SessionNumber} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(sessionId, cancellationToken);
    }

    private async Task<CountSession> LoadSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        return await db.CountSessions.FirstOrDefaultAsync(existing => existing.Id == sessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(CountSession), sessionId);
    }

    private static CountSessionSummaryDto ToSummary(CountSession session, IReadOnlyList<CountLine> lines)
    {
        return new CountSessionSummaryDto(
            session.Id,
            session.SessionNumber,
            session.Status,
            session.IsBlind,
            session.TolerancePercent,
            lines.Count,
            lines.Count(line => line.CountedQuantity is not null),
            lines.Count(line => line.Difference is { } difference && difference != 0),
            session.CreatedAtUtc,
            session.PostedAtUtc,
            session.PostedBy);
    }
}
