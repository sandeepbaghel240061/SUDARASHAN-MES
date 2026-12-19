using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Electronics;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Electronics;

public interface IMoistureSensitiveService
{
    Task<PagedResult<MoistureItemDto>> ListAsync(
        PageRequest page,
        MoistureItemFilter filter,
        CancellationToken cancellationToken = default);

    Task<MoistureItemDto> GetAsync(Guid moistureItemId, CancellationToken cancellationToken = default);
    Task<MoistureItemDto> RegisterAsync(MoistureItemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes the package out of its bag or dry cabinet: the floor life clock starts (electronics.operate).</summary>
    Task<MoistureItemDto> OpenAsync(Guid moistureItemId, CancellationToken cancellationToken = default);

    Task<MoistureItemDto> StoreDryAsync(Guid moistureItemId, StoreDryRequest request, CancellationToken cancellationToken = default);
    Task<MoistureItemDto> BakeAsync(Guid moistureItemId, BakeRequest request, CancellationToken cancellationToken = default);
    Task<MoistureItemDto> ConsumeAsync(Guid moistureItemId, CancellationToken cancellationToken = default);
    Task<MoistureItemDto> ScrapAsync(Guid moistureItemId, ScrapRequest request, CancellationToken cancellationToken = default);

    /// <summary>Whether the package may be placed on a board now, with the reason when it may not.</summary>
    Task<UsabilityCheckDto> CheckAsync(string code, CancellationToken cancellationToken = default);
}

/// <summary>Floor life tracking of moisture sensitive components.</summary>
internal sealed class MoistureSensitiveService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock)
    : IMoistureSensitiveService
{
    public async Task<PagedResult<MoistureItemDto>> ListAsync(
        PageRequest page,
        MoistureItemFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var items = db.MoistureSensitiveItems.AsNoTracking().AsQueryable();
        if (filter.Status is { } status)
        {
            items = items.Where(item => item.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            items = items.Where(item => EF.Functions.Like(item.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(item.Name.ToUpper(), pattern, "\\"));
        }
        if (filter.OnlyAtRisk == true)
        {
            // The remaining time is computed from the clock, so the candidates are exposed packages (a small set).
            var exposed = await items
                .Where(item => item.Status == MoistureItemStatus.Exposed)
                .ToListAsync(cancellationToken);
            var now = clock.UtcNow;
            var atRisk = exposed
                .Where(item => item.RemainingHoursAt(now) is { } remaining && remaining <= filter.AtRiskHours)
                .OrderBy(item => item.RemainingHoursAt(now))
                .ToList();
            var atRiskPage = atRisk.Skip(page.Skip).Take(page.SafePageSize).ToList();
            return new PagedResult<MoistureItemDto>(
                await ToDtosAsync(atRiskPage, cancellationToken),
                atRisk.Count,
                page.SafePage,
                page.SafePageSize);
        }
        var totalCount = await items.CountAsync(cancellationToken);
        var pageOfItems = await items
            .OrderBy(item => item.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<MoistureItemDto>(
            await ToDtosAsync(pageOfItems, cancellationToken),
            totalCount,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<MoistureItemDto> GetAsync(Guid moistureItemId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var item = await db.MoistureSensitiveItems
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == moistureItemId, cancellationToken)
            ?? throw new NotFoundException("Moisture sensitive package", moistureItemId);
        return (await ToDtosAsync([item], cancellationToken))[0];
    }

    public async Task<MoistureItemDto> RegisterAsync(MoistureItemRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Manage, cancellationToken);
        var item = new MoistureSensitiveItem(
            request.Code,
            request.Name,
            request.MaterialId,
            request.MaterialLotId,
            request.Level,
            request.LabelFloorLifeHours,
            request.BagSealedExpiryDate,
            request.StorageLocation);
        if (request.MaterialId is { } materialId && !await db.Materials.AnyAsync(material => material.Id == materialId, cancellationToken))
        {
            throw new ValidationFailedException("materialId", "Material not found.");
        }
        if (await db.MoistureSensitiveItems.AnyAsync(existing => existing.Code == item.Code, cancellationToken))
        {
            throw new ConflictException($"Package '{item.Code}' is already registered.");
        }
        db.MoistureSensitiveItems.Add(item);
        audit.Record(
            AuditAction.Created,
            nameof(MoistureSensitiveItem),
            item.Id.ToString(),
            $"Registered package {item.Code} ({item.MoistureLevel})");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([item], cancellationToken))[0];
    }

    public Task<MoistureItemDto> OpenAsync(Guid moistureItemId, CancellationToken cancellationToken = default)
    {
        return OperateAsync(moistureItemId, item => item.Expose(clock.UtcNow), "Opened, floor life clock started", cancellationToken);
    }

    public Task<MoistureItemDto> StoreDryAsync(
        Guid moistureItemId,
        StoreDryRequest request,
        CancellationToken cancellationToken = default)
    {
        return OperateAsync(
            moistureItemId,
            item => item.StoreDry(clock.UtcNow, request.StorageLocation),
            "Stored dry, clock paused",
            cancellationToken);
    }

    public Task<MoistureItemDto> BakeAsync(Guid moistureItemId, BakeRequest request, CancellationToken cancellationToken = default)
    {
        return OperateAsync(
            moistureItemId,
            item => item.Bake(clock.UtcNow, request.BakeHours, request.TemperatureCelsius),
            $"Baked for {request.BakeHours} hours, floor life reset",
            cancellationToken);
    }

    public Task<MoistureItemDto> ConsumeAsync(Guid moistureItemId, CancellationToken cancellationToken = default)
    {
        return OperateAsync(moistureItemId, item => item.Consume(), "Used up", cancellationToken);
    }

    public Task<MoistureItemDto> ScrapAsync(Guid moistureItemId, ScrapRequest request, CancellationToken cancellationToken = default)
    {
        return OperateAsync(moistureItemId, item => item.Scrap(request.Reason), $"Scrapped: {request.Reason}", cancellationToken);
    }

    public async Task<UsabilityCheckDto> CheckAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var normalizedCode = (code ?? "").Trim().ToUpperInvariant();
        var item = await db.MoistureSensitiveItems
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Code == normalizedCode, cancellationToken)
            ?? throw new NotFoundException("Moisture sensitive package", code ?? "");
        var reason = item.ReasonNotUsable(clock.UtcNow)
            ?? (item.Status == MoistureItemStatus.Exposed ? null : $"The package is {item.Status}; open it first so the floor life is counted.");
        return new UsabilityCheckDto(item.Code, reason is null, reason);
    }

    private async Task<MoistureItemDto> OperateAsync(
        Guid moistureItemId,
        Action<MoistureSensitiveItem> operation,
        string auditDescription,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Electronics.Operate, cancellationToken);
        var item = await db.MoistureSensitiveItems
            .FirstOrDefaultAsync(existing => existing.Id == moistureItemId, cancellationToken)
            ?? throw new NotFoundException("Moisture sensitive package", moistureItemId);
        operation(item);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(MoistureSensitiveItem),
            item.Id.ToString(),
            $"Package {item.Code}: {auditDescription}");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([item], cancellationToken))[0];
    }

    private async Task<IReadOnlyList<MoistureItemDto>> ToDtosAsync(
        IReadOnlyList<MoistureSensitiveItem> items,
        CancellationToken cancellationToken)
    {
        var materialIds = items.Where(item => item.MaterialId is not null).Select(item => item.MaterialId!.Value).Distinct().ToList();
        var materialCodes = await db.Materials
            .AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var now = clock.UtcNow;
        var dtos = new List<MoistureItemDto>();
        foreach (var item in items)
        {
            var remainingHours = item.RemainingHoursAt(now);
            DateTimeOffset? expiresAt = item.Status == MoistureItemStatus.Exposed && remainingHours is { } hours
                ? now.AddHours((double)hours)
                : null;
            var reason = item.ReasonNotUsable(now);
            var materialCode = item.MaterialId is { } materialId && materialCodes.TryGetValue(materialId, out var code) ? code : null;
            dtos.Add(new MoistureItemDto(
                item.Id,
                item.Code,
                item.Name,
                item.MaterialId,
                materialCode,
                item.MaterialLotId,
                item.MoistureLevel,
                item.Status,
                item.FloorLifeHours,
                Math.Round(item.ExposureHoursAt(now), 2),
                remainingHours is { } remaining ? Math.Round(remaining, 2) : null,
                item.ExposureStartedAtUtc,
                expiresAt,
                item.BagSealedExpiryDate,
                item.StorageLocation,
                item.BakeCount,
                item.LastBakedAtUtc,
                reason is null,
                reason,
                item.Version));
        }
        return dtos;
    }
}
