using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Electronics;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Electronics;

public interface ISolderPasteService
{
    Task<PagedResult<SolderPasteDto>> ListAsync(PageRequest page, SolderPasteFilter filter, CancellationToken cancellationToken = default);
    Task<SolderPasteDto> GetAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default);
    Task<SolderPasteDto> RegisterAsync(SolderPasteRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes the jar out of the refrigerator; the warm-up time starts (electronics.operate).</summary>
    Task<SolderPasteDto> StartThawAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default);

    /// <summary>Opens the jar and loads it on the printer. Refused before the minimum warm-up time has passed.</summary>
    Task<SolderPasteDto> OpenAsync(Guid solderPasteJarId, OpenJarRequest request, CancellationToken cancellationToken = default);

    Task<SolderPasteDto> ConsumeAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default);
    Task<SolderPasteDto> DiscardAsync(Guid solderPasteJarId, DiscardRequest request, CancellationToken cancellationToken = default);

    /// <summary>Whether the jar may be printed with now, with the reason when it may not.</summary>
    Task<UsabilityCheckDto> CheckAsync(string code, CancellationToken cancellationToken = default);
}

/// <summary>Solder paste jars: refrigeration, warm-up, time on the stencil and expiry.</summary>
internal sealed class SolderPasteService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock)
    : ISolderPasteService
{
    public async Task<PagedResult<SolderPasteDto>> ListAsync(
        PageRequest page,
        SolderPasteFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var jars = db.SolderPasteJars.AsNoTracking().AsQueryable();
        if (filter.Status is { } status)
        {
            jars = jars.Where(jar => jar.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            jars = jars.Where(jar => EF.Functions.Like(jar.Code.ToUpper(), pattern, "\\")
                || (jar.SupplierLotNumber != null && EF.Functions.Like(jar.SupplierLotNumber.ToUpper(), pattern, "\\")));
        }
        var totalCount = await jars.CountAsync(cancellationToken);
        var pageOfJars = await jars
            .OrderBy(jar => jar.ExpiryDate)
            .ThenBy(jar => jar.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<SolderPasteDto>(
            await ToDtosAsync(pageOfJars, cancellationToken),
            totalCount,
            page.SafePage,
            page.SafePageSize);
    }

    public async Task<SolderPasteDto> GetAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var jar = await db.SolderPasteJars
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Id == solderPasteJarId, cancellationToken)
            ?? throw new NotFoundException("Solder paste jar", solderPasteJarId);
        return (await ToDtosAsync([jar], cancellationToken))[0];
    }

    public async Task<SolderPasteDto> RegisterAsync(SolderPasteRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Manage, cancellationToken);
        var jar = new SolderPasteJar(
            request.Code,
            request.MaterialId,
            request.MaterialLotId,
            request.SupplierLotNumber,
            request.ExpiryDate,
            request.MinimumThawHours ?? SolderPasteJar.DefaultMinimumThawHours,
            request.MaximumOutOfRefrigeratorHours ?? SolderPasteJar.DefaultMaximumOutOfRefrigeratorHours,
            request.MaximumUseHours ?? SolderPasteJar.DefaultMaximumUseHours,
            request.StorageLocation ?? "Refrigerator");
        if (request.MaterialId is { } materialId && !await db.Materials.AnyAsync(material => material.Id == materialId, cancellationToken))
        {
            throw new ValidationFailedException("materialId", "Material not found.");
        }
        if (await db.SolderPasteJars.AnyAsync(existing => existing.Code == jar.Code, cancellationToken))
        {
            throw new ConflictException($"Jar '{jar.Code}' is already registered.");
        }
        db.SolderPasteJars.Add(jar);
        audit.Record(AuditAction.Created, nameof(SolderPasteJar), jar.Id.ToString(), $"Registered solder paste jar {jar.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([jar], cancellationToken))[0];
    }

    public Task<SolderPasteDto> StartThawAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default)
    {
        return OperateAsync(solderPasteJarId, jar => jar.StartThaw(clock.UtcNow), "Taken out of the refrigerator", cancellationToken);
    }

    public Task<SolderPasteDto> OpenAsync(Guid solderPasteJarId, OpenJarRequest request, CancellationToken cancellationToken = default)
    {
        return OperateAsync(
            solderPasteJarId,
            jar => jar.Open(clock.UtcNow, guard.ActorName, request.UsedOn),
            $"Opened and loaded on {request.UsedOn ?? "a printer"}",
            cancellationToken);
    }

    public Task<SolderPasteDto> ConsumeAsync(Guid solderPasteJarId, CancellationToken cancellationToken = default)
    {
        return OperateAsync(solderPasteJarId, jar => jar.Consume(), "Used up", cancellationToken);
    }

    public Task<SolderPasteDto> DiscardAsync(Guid solderPasteJarId, DiscardRequest request, CancellationToken cancellationToken = default)
    {
        return OperateAsync(solderPasteJarId, jar => jar.Discard(request.Reason), $"Discarded: {request.Reason}", cancellationToken);
    }

    public async Task<UsabilityCheckDto> CheckAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Electronics.Read, cancellationToken);
        var normalizedCode = (code ?? "").Trim().ToUpperInvariant();
        var jar = await db.SolderPasteJars
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Code == normalizedCode, cancellationToken)
            ?? throw new NotFoundException("Solder paste jar", code ?? "");
        var reason = jar.ReasonNotUsable(clock.UtcNow)
            ?? (jar.Status == SolderPasteStatus.InUse ? null : $"The jar is {jar.Status}; open it before printing.");
        return new UsabilityCheckDto(jar.Code, reason is null, reason);
    }

    private async Task<SolderPasteDto> OperateAsync(
        Guid solderPasteJarId,
        Action<SolderPasteJar> operation,
        string auditDescription,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Electronics.Operate, cancellationToken);
        var jar = await db.SolderPasteJars
            .FirstOrDefaultAsync(existing => existing.Id == solderPasteJarId, cancellationToken)
            ?? throw new NotFoundException("Solder paste jar", solderPasteJarId);
        operation(jar);
        audit.Record(AuditAction.BusinessEvent, nameof(SolderPasteJar), jar.Id.ToString(), $"Jar {jar.Code}: {auditDescription}");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([jar], cancellationToken))[0];
    }

    private async Task<IReadOnlyList<SolderPasteDto>> ToDtosAsync(
        IReadOnlyList<SolderPasteJar> jars,
        CancellationToken cancellationToken)
    {
        var materialIds = jars.Where(jar => jar.MaterialId is not null).Select(jar => jar.MaterialId!.Value).Distinct().ToList();
        var materialCodes = await db.Materials
            .AsNoTracking()
            .Where(material => materialIds.Contains(material.Id))
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var now = clock.UtcNow;
        var dtos = new List<SolderPasteDto>();
        foreach (var jar in jars)
        {
            var reason = jar.ReasonNotUsable(now);
            var materialCode = jar.MaterialId is { } materialId && materialCodes.TryGetValue(materialId, out var code) ? code : null;
            dtos.Add(new SolderPasteDto(
                jar.Id,
                jar.Code,
                jar.MaterialId,
                materialCode,
                jar.MaterialLotId,
                jar.SupplierLotNumber,
                jar.ExpiryDate,
                jar.Status,
                jar.StorageLocation,
                jar.MinimumThawHours,
                jar.MaximumOutOfRefrigeratorHours,
                jar.MaximumUseHours,
                jar.ThawStartedAtUtc,
                jar.ReadyAtUtc,
                jar.OpenedAtUtc,
                jar.OpenedBy,
                jar.UsedOn,
                jar.MustBeUsedBeforeUtc,
                jar.Status == SolderPasteStatus.Thawing && reason is null && now >= jar.ReadyAtUtc,
                reason is null && jar.Status == SolderPasteStatus.InUse,
                reason,
                jar.EndReason,
                jar.Version));
        }
        return dtos;
    }
}
