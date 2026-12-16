using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Audit;

public sealed record AuditEntryDto(Guid Id, DateTimeOffset OccurredAtUtc, string? UserName, AuditAction Action, string EntityType, string EntityId,
    string? Changes, string? Reason, string? CorrelationId);

public sealed record AuditQuery(string? EntityType = null, string? EntityId = null, string? UserName = null, AuditAction? Action = null,
    DateTimeOffset? FromUtc = null, DateTimeOffset? ToUtc = null);

public interface IAuditQueryService
{
    Task<PagedResult<AuditEntryDto>> SearchAsync(AuditQuery query, PageRequest page, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetEntityTypesAsync(CancellationToken ct = default);
}

internal sealed class AuditQueryService(IApplicationDbContext db, IAccessGuard guard, ICurrentUser user) : IAuditQueryService
{
    public async Task<PagedResult<AuditEntryDto>> SearchAsync(AuditQuery query, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Audit.Read, ct);
        var q = db.AuditEntries.AsNoTracking().Where(a => a.TenantId == user.TenantId);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) q = q.Where(a => a.EntityType == query.EntityType);
        if (!string.IsNullOrWhiteSpace(query.EntityId)) q = q.Where(a => a.EntityId == query.EntityId);
        if (!string.IsNullOrWhiteSpace(query.UserName)) q = q.Where(a => a.UserName == query.UserName);
        if (query.Action is { } act) q = q.Where(a => a.Action == act);
        if (query.FromUtc is { } from) q = q.Where(a => a.OccurredAtUtc >= from);
        if (query.ToUtc is { } to) q = q.Where(a => a.OccurredAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var p = QueryExtensions.LikePattern(page.Search);
            q = q.Where(a => EF.Functions.Like(a.EntityType.ToUpper(), p, "\\") || (a.Reason != null && EF.Functions.Like(a.Reason.ToUpper(), p, "\\")));
        }
        return await q.OrderByDescending(a => a.OccurredAtUtc)
            .Select(a => new AuditEntryDto(a.Id, a.OccurredAtUtc, a.UserName, a.Action, a.EntityType, a.EntityId, a.Changes, a.Reason, a.CorrelationId))
            .ToPagedAsync(page, ct);
    }

    public async Task<IReadOnlyList<string>> GetEntityTypesAsync(CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Audit.Read, ct);
        return await db.AuditEntries.AsNoTracking().Where(a => a.TenantId == user.TenantId).Select(a => a.EntityType).Distinct().OrderBy(x => x).ToListAsync(ct);
    }
}
