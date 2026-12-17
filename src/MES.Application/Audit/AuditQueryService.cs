using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Audit;

public sealed record AuditEntryDto(
    Guid Id,
    DateTimeOffset OccurredAtUtc,
    string? UserName,
    AuditAction Action,
    string EntityType,
    string EntityId,
    string? Changes,
    string? Reason,
    string? CorrelationId);

public sealed record AuditQuery(
    string? EntityType = null,
    string? EntityId = null,
    string? UserName = null,
    AuditAction? Action = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null);

public interface IAuditQueryService
{
    Task<PagedResult<AuditEntryDto>> SearchAsync(
        AuditQuery query,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetEntityTypesAsync(CancellationToken cancellationToken = default);
}

internal sealed class AuditQueryService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    ICurrentUser user) : IAuditQueryService
{
    public async Task<PagedResult<AuditEntryDto>> SearchAsync(
        AuditQuery query,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Audit.Read, cancellationToken);
        var auditEntryQuery = dbContext.AuditEntries
            .AsNoTracking()
            .Where(auditEntry => auditEntry.TenantId == user.TenantId);
        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.EntityType == query.EntityType);
        }
        if (!string.IsNullOrWhiteSpace(query.EntityId))
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.EntityId == query.EntityId);
        }
        if (!string.IsNullOrWhiteSpace(query.UserName))
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.UserName == query.UserName);
        }
        if (query.Action is { } action)
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.Action == action);
        }
        if (query.FromUtc is { } from)
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.OccurredAtUtc >= from);
        }
        if (query.ToUtc is { } to)
        {
            auditEntryQuery = auditEntryQuery.Where(auditEntry => auditEntry.OccurredAtUtc <= to);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var searchPattern = QueryExtensions.LikePattern(page.Search);
            auditEntryQuery = auditEntryQuery.Where(auditEntry => EF.Functions.Like(
                auditEntry.EntityType.ToUpper(),
                searchPattern,
                "\\")
                || (auditEntry.Reason != null && EF.Functions.Like(auditEntry.Reason.ToUpper(), searchPattern, "\\")));
        }
        return await auditEntryQuery.OrderByDescending(auditEntry => auditEntry.OccurredAtUtc)
            .Select(auditEntry => new AuditEntryDto(
                auditEntry.Id,
                auditEntry.OccurredAtUtc,
                auditEntry.UserName,
                auditEntry.Action,
                auditEntry.EntityType,
                auditEntry.EntityId,
                auditEntry.Changes,
                auditEntry.Reason,
                auditEntry.CorrelationId))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetEntityTypesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Audit.Read, cancellationToken);
        return await dbContext.AuditEntries
            .AsNoTracking()
            .Where(auditEntry => auditEntry.TenantId == user.TenantId)
            .Select(auditEntry => auditEntry.EntityType)
            .Distinct()
            .OrderBy(auditEntry => auditEntry)
            .ToListAsync(cancellationToken);
    }
}
