using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ShopSupport;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ShopSupport;

public interface IIssueService
{
    Task<IssueDto> ReportAsync(ReportIssueRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<IssueDto>> ListAsync(PageRequest page, IssueFilter filter, CancellationToken cancellationToken = default);
    Task<IssueDto> GetAsync(Guid issueId, CancellationToken cancellationToken = default);
    Task<IssueDto> AssignAsync(Guid issueId, AssignIssueRequest request, CancellationToken cancellationToken = default);
    Task<IssueDto> CommentAsync(Guid issueId, CommentIssueRequest request, CancellationToken cancellationToken = default);
    Task<IssueDto> ResolveAsync(Guid issueId, ResolveIssueRequest request, CancellationToken cancellationToken = default);
    Task<IssueDto> CloseAsync(Guid issueId, CancellationToken cancellationToken = default);
    Task<IssueDto> ReopenAsync(Guid issueId, CancellationToken cancellationToken = default);
    Task<int> EscalateOverdueAsync(CancellationToken cancellationToken = default);
    Task<IssueOverviewDto> OverviewAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Issue management: anyone on the shop floor reports a problem; it gets a due date by severity, an owner, comments
/// and a resolution. The person who solved it is not the one who closes it. Overdue issues can be escalated.
/// </summary>
internal sealed class IssueService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IIssueService
{
    public async Task<IssueDto> ReportAsync(ReportIssueRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Report, cancellationToken);
        var now = clock.UtcNow;
        var number = "ISS-" + now.ToString("yyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var issue = new ShopIssue(
            number,
            request.Title,
            request.Description,
            request.Category,
            request.Severity,
            guard.ActorName,
            request.PlantId,
            request.ProductionOrderNumber,
            request.EquipmentCode,
            now,
            now.AddHours(ShopIssue.DueHours(request.Severity)));
        db.ShopIssues.Add(issue);
        audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), issue.Id.ToString(), $"Issue {issue.Number} reported ({issue.Severity}): {issue.Title}");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issue.Id, cancellationToken);
    }

    public async Task<PagedResult<IssueDto>> ListAsync(PageRequest page, IssueFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Read, cancellationToken);
        var issues = db.ShopIssues.AsNoTracking();
        if (filter.Status is { } status)
        {
            issues = issues.Where(issue => issue.Status == status);
        }
        if (filter.Severity is { } severity)
        {
            issues = issues.Where(issue => issue.Severity == severity);
        }
        if (filter.Category is { } category)
        {
            issues = issues.Where(issue => issue.Category == category);
        }
        if (!string.IsNullOrWhiteSpace(filter.AssignedTo))
        {
            var assignedTo = filter.AssignedTo;
            issues = issues.Where(issue => issue.AssignedTo == assignedTo);
        }
        if (filter.OverdueOnly)
        {
            var now = clock.UtcNow;
            issues = issues.Where(issue => (issue.Status == IssueStatus.Open || issue.Status == IssueStatus.InProgress) && issue.DueUtc < now);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            issues = issues.Where(issue => EF.Functions.Like(issue.Title.ToUpper(), pattern, "\\") || EF.Functions.Like(issue.Number.ToUpper(), pattern, "\\"));
        }
        var total = await issues.CountAsync(cancellationToken);
        var pageOfIssues = await issues.OrderByDescending(issue => issue.Severity).ThenBy(issue => issue.DueUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<IssueDto>(await ToDtosAsync(pageOfIssues, cancellationToken), total, page.SafePage, page.SafePageSize);
    }

    public async Task<IssueDto> GetAsync(Guid issueId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Read, cancellationToken);
        var issue = await db.ShopIssues.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == issueId, cancellationToken)
            ?? throw new NotFoundException(nameof(ShopIssue), issueId);
        return (await ToDtosAsync([issue], cancellationToken)).Single();
    }

    public async Task<IssueDto> AssignAsync(Guid issueId, AssignIssueRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Manage, cancellationToken);
        var issue = await LoadAsync(issueId, cancellationToken);
        issue.Assign(request.Assignee);
        audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), issue.Id.ToString(), $"Issue {issue.Number} assigned to {issue.AssignedTo}");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issueId, cancellationToken);
    }

    public async Task<IssueDto> CommentAsync(Guid issueId, CommentIssueRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Report, cancellationToken);
        await LoadAsync(issueId, cancellationToken);
        db.IssueComments.Add(new IssueComment(issueId, guard.ActorName, request.Text, clock.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issueId, cancellationToken);
    }

    public async Task<IssueDto> ResolveAsync(Guid issueId, ResolveIssueRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Resolve, cancellationToken);
        var issue = await LoadAsync(issueId, cancellationToken);
        issue.Resolve(request.Resolution, clock.UtcNow);
        db.IssueComments.Add(new IssueComment(issueId, guard.ActorName, "Resolved: " + request.Resolution, clock.UtcNow));
        audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), issue.Id.ToString(), $"Issue {issue.Number} resolved");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issueId, cancellationToken);
    }

    public async Task<IssueDto> CloseAsync(Guid issueId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Manage, cancellationToken);
        var issue = await LoadAsync(issueId, cancellationToken);
        // The resolver is the author of the "Resolved:" comment.
        var resolver = await db.IssueComments.AsNoTracking()
            .Where(comment => comment.IssueId == issueId && comment.Text.StartsWith("Resolved: "))
            .OrderByDescending(comment => comment.AtUtc)
            .Select(comment => comment.Author)
            .FirstOrDefaultAsync(cancellationToken);
        issue.Close(guard.ActorName, resolver);
        audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), issue.Id.ToString(), $"Issue {issue.Number} closed");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issueId, cancellationToken);
    }

    public async Task<IssueDto> ReopenAsync(Guid issueId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Manage, cancellationToken);
        var issue = await LoadAsync(issueId, cancellationToken);
        issue.Reopen(clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), issue.Id.ToString(), $"Issue {issue.Number} reopened");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(issueId, cancellationToken);
    }

    public async Task<int> EscalateOverdueAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Manage, cancellationToken);
        var now = clock.UtcNow;
        var overdue = await db.ShopIssues
            .Where(issue => (issue.Status == IssueStatus.Open || issue.Status == IssueStatus.InProgress) && issue.DueUtc < now)
            .ToListAsync(cancellationToken);
        var escalated = 0;
        foreach (var issue in overdue)
        {
            if (issue.Escalate())
            {
                escalated += 1;
                db.IssueComments.Add(new IssueComment(issue.Id, "system", $"Escalated to level {issue.EscalationLevel}: overdue.", now));
                // The next escalation comes after the same time again.
                issue.ExtendDue(now.AddHours(ShopIssue.DueHours(issue.Severity)));
            }
        }
        if (escalated > 0)
        {
            audit.Record(AuditAction.BusinessEvent, nameof(ShopIssue), "escalation", $"{escalated} overdue issues escalated");
            await db.SaveChangesAsync(cancellationToken);
        }
        return escalated;
    }

    public async Task<IssueOverviewDto> OverviewAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Issues.Read, cancellationToken);
        var now = clock.UtcNow;
        var open = await db.ShopIssues.AsNoTracking()
            .Where(issue => issue.Status == IssueStatus.Open || issue.Status == IssueStatus.InProgress)
            .ToListAsync(cancellationToken);
        return new IssueOverviewDto(
            open.Count(issue => issue.Status == IssueStatus.Open),
            open.Count(issue => issue.Status == IssueStatus.InProgress),
            open.Count(issue => issue.IsOverdue(now)),
            open.Count(issue => issue.Severity == IssueSeverity.Critical),
            open.Count(issue => issue.EscalationLevel > 0));
    }

    private async Task<ShopIssue> LoadAsync(Guid issueId, CancellationToken cancellationToken)
    {
        return await db.ShopIssues.FirstOrDefaultAsync(existing => existing.Id == issueId, cancellationToken)
            ?? throw new NotFoundException(nameof(ShopIssue), issueId);
    }

    private async Task<List<IssueDto>> ToDtosAsync(IReadOnlyList<ShopIssue> issues, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var ids = issues.Select(issue => issue.Id).ToList();
        var comments = await db.IssueComments.AsNoTracking().Where(comment => ids.Contains(comment.IssueId)).OrderBy(comment => comment.AtUtc).ToListAsync(cancellationToken);
        return issues
            .Select(issue => new IssueDto(
                issue.Id,
                issue.Number,
                issue.Title,
                issue.Description,
                issue.Category,
                issue.Severity,
                issue.Status,
                issue.ReportedBy,
                issue.AssignedTo,
                issue.ProductionOrderNumber,
                issue.EquipmentCode,
                issue.ReportedAtUtc,
                issue.DueUtc,
                issue.IsOverdue(now),
                issue.ResolvedAtUtc,
                issue.Resolution,
                issue.EscalationLevel,
                comments.Where(comment => comment.IssueId == issue.Id).Select(comment => new IssueCommentDto(comment.Author, comment.Text, comment.AtUtc)).ToList()))
            .ToList();
    }
}
