using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Quality;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface ICorrectiveActionService
{
    Task<PagedResult<CapaSummaryDto>> ListAsync(PageRequest page, CapaFilter filter, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> GetAsync(Guid correctiveActionId, CancellationToken cancellationToken = default);

    /// <summary>Opens a CAPA, optionally for nonconformances (they are linked to it).</summary>
    Task<CapaDetailDto> CreateAsync(CreateCapaRequest request, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> UpdateAsync(Guid correctiveActionId, UpdateCapaRequest request, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> AddRootCauseAsync(Guid correctiveActionId, RootCauseRequest request, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> ConfirmRootCauseAsync(
        Guid correctiveActionId,
        Guid rootCauseId,
        bool isConfirmed,
        CancellationToken cancellationToken = default);

    Task<CapaDetailDto> RemoveRootCauseAsync(Guid correctiveActionId, Guid rootCauseId, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> AddActionAsync(Guid correctiveActionId, CapaActionRequest request, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> CompleteActionAsync(
        Guid correctiveActionId,
        Guid actionId,
        string? result,
        CancellationToken cancellationToken = default);

    Task<CapaDetailDto> CancelActionAsync(
        Guid correctiveActionId,
        Guid actionId,
        string? reason,
        CancellationToken cancellationToken = default);

    /// <summary>D4 → D5: the problem is described and a root cause confirmed.</summary>
    Task<CapaDetailDto> StartActionsAsync(Guid correctiveActionId, CancellationToken cancellationToken = default);

    /// <summary>D6 → D7/D8: all actions are done; the CAPA waits for the effectiveness check.</summary>
    Task<CapaDetailDto> RequestVerificationAsync(Guid correctiveActionId, CancellationToken cancellationToken = default);

    /// <summary>D8: effectiveness check by someone other than the owner.</summary>
    Task<CapaDetailDto> VerifyAsync(Guid correctiveActionId, VerifyCapaRequest request, CancellationToken cancellationToken = default);

    Task<CapaDetailDto> CancelAsync(Guid correctiveActionId, string? reason, CancellationToken cancellationToken = default);
}

/// <summary>Corrective and preventive actions worked through the 8D steps.</summary>
internal sealed class CorrectiveActionService(
    QualityData data,
    IAccessGuard guard,
    IAuditTrail audit) : ICorrectiveActionService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<CapaSummaryDto>> ListAsync(
        PageRequest page,
        CapaFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var correctiveActions = Db.CorrectiveActions.AsNoTracking();
        if (filter.Status is { } status)
        {
            correctiveActions = correctiveActions.Where(correctiveAction => correctiveAction.Status == status);
        }
        if (filter.OpenOnly || filter.OverdueOnly)
        {
            correctiveActions = correctiveActions.Where(correctiveAction => correctiveAction.Status != CorrectiveActionStatus.Closed
                && correctiveAction.Status != CorrectiveActionStatus.Cancelled);
        }
        if (filter.OverdueOnly)
        {
            var today = data.Today;
            correctiveActions = correctiveActions.Where(correctiveAction => correctiveAction.DueDate != null
                && correctiveAction.DueDate < today);
        }
        if (!string.IsNullOrWhiteSpace(filter.Owner))
        {
            var owner = filter.Owner.Trim().ToUpper();
            correctiveActions = correctiveActions.Where(correctiveAction => correctiveAction.Owner.ToUpper() == owner);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            correctiveActions = correctiveActions.Where(correctiveAction => EF.Functions.Like(correctiveAction.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(correctiveAction.Title.ToUpper(), pattern, "\\"));
        }
        var totalCount = await correctiveActions.CountAsync(cancellationToken);
        var pageOfCorrectiveActions = await correctiveActions
            .Include(correctiveAction => correctiveAction.Actions)
            .OrderByDescending(correctiveAction => correctiveAction.OpenedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await SummariesAsync(pageOfCorrectiveActions, cancellationToken);
        return new PagedResult<CapaSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<CapaDetailDto> GetAsync(Guid correctiveActionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var correctiveAction = await Db.CorrectiveActions
            .AsNoTracking()
            .Include(existing => existing.Actions)
            .Include(existing => existing.RootCauses)
            .AsSplitQuery()
            .FirstOrDefaultAsync(existing => existing.Id == correctiveActionId, cancellationToken)
            ?? throw new NotFoundException("CAPA", correctiveActionId);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> CreateAsync(CreateCapaRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var nonconformanceIds = request.NonconformanceIds ?? [];
        var nonconformances = await Db.Nonconformances
            .Where(nonconformance => nonconformanceIds.Contains(nonconformance.Id))
            .ToListAsync(cancellationToken);
        if (nonconformances.Count != nonconformanceIds.Distinct().Count())
        {
            throw new ValidationFailedException("nonconformanceIds", "One or more nonconformances were not found.");
        }
        var owner = string.IsNullOrWhiteSpace(request.Owner) ? guard.ActorName : request.Owner;
        var number = await data.NextCorrectiveActionNumberAsync(cancellationToken);
        var source = request.Source;
        if (string.IsNullOrWhiteSpace(source) && nonconformances.Count > 0)
        {
            source = "Nonconformance " + string.Join(", ", nonconformances.Select(nonconformance => nonconformance.Number));
        }
        var correctiveAction = new CorrectiveAction(
            number,
            request.Type,
            request.Title,
            source,
            request.PlantId,
            owner,
            request.DueDate,
            data.Now,
            guard.ActorName);
        Db.CorrectiveActions.Add(correctiveAction);
        foreach (var nonconformance in nonconformances)
        {
            nonconformance.LinkCorrectiveAction(correctiveAction.Id);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(CorrectiveAction),
            correctiveAction.Id.ToString(),
            $"CAPA {number} opened ({request.Type}), owner {owner}");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> UpdateAsync(
        Guid correctiveActionId,
        UpdateCapaRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(correctiveAction, expectedVersion);
        }
        correctiveAction.UpdateHeader(request.Title, request.Source, request.Owner, request.DueDate);
        correctiveAction.UpdateEightDisciplines(new EightDisciplinesData(
            request.TeamMembers,
            request.ProblemStatement,
            request.ContainmentSummary,
            request.RootCauseSummary,
            request.PreventRecurrence));
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> AddRootCauseAsync(
        Guid correctiveActionId,
        RootCauseRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.AddRootCause(request.Method, request.Category, request.Description, request.WhyChain, request.IsConfirmed);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> ConfirmRootCauseAsync(
        Guid correctiveActionId,
        Guid rootCauseId,
        bool isConfirmed,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.SetRootCauseConfirmed(rootCauseId, isConfirmed);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> RemoveRootCauseAsync(
        Guid correctiveActionId,
        Guid rootCauseId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.RemoveRootCause(rootCauseId);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> AddActionAsync(
        Guid correctiveActionId,
        CapaActionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.AddAction(request.Type, request.Description, request.Responsible, request.DueDate);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> CompleteActionAsync(
        Guid correctiveActionId,
        Guid actionId,
        string? result,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.CompleteAction(actionId, result, data.Now, guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> CancelActionAsync(
        Guid correctiveActionId,
        Guid actionId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.CancelAction(actionId, reason, data.Now, guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> StartActionsAsync(Guid correctiveActionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.StartActions();
        RecordStep(correctiveAction, "root cause confirmed; actions in progress");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> RequestVerificationAsync(Guid correctiveActionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.RequestVerification();
        RecordStep(correctiveAction, "actions done; awaiting effectiveness check");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> VerifyAsync(
        Guid correctiveActionId,
        VerifyCapaRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.Verify(request.IsEffective, request.Evidence, data.Now, guard.ActorName);
        RecordStep(
            correctiveAction,
            request.IsEffective ? "verified effective and closed" : "verified NOT effective; back to actions");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    public async Task<CapaDetailDto> CancelAsync(
        Guid correctiveActionId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Capa, cancellationToken);
        var correctiveAction = await LoadAsync(correctiveActionId, cancellationToken);
        correctiveAction.Cancel(reason, data.Now);
        RecordStep(correctiveAction, $"cancelled ({correctiveAction.CancelReason})");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(correctiveAction, cancellationToken);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private void RecordStep(CorrectiveAction correctiveAction, string step)
    {
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(CorrectiveAction),
            correctiveAction.Id.ToString(),
            $"CAPA {correctiveAction.Number}: {step}");
    }

    private async Task<CorrectiveAction> LoadAsync(Guid correctiveActionId, CancellationToken cancellationToken)
    {
        return await Db.CorrectiveActions
            .Include(existing => existing.Actions)
            .Include(existing => existing.RootCauses)
            .AsSplitQuery()
            .FirstOrDefaultAsync(existing => existing.Id == correctiveActionId, cancellationToken)
            ?? throw new NotFoundException("CAPA", correctiveActionId);
    }

    private async Task<List<CapaSummaryDto>> SummariesAsync(
        IReadOnlyList<CorrectiveAction> correctiveActions,
        CancellationToken cancellationToken)
    {
        var correctiveActionIds = correctiveActions.Select(correctiveAction => correctiveAction.Id).ToList();
        var nonconformanceCounts = await Db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => nonconformance.CorrectiveActionId != null
                && correctiveActionIds.Contains(nonconformance.CorrectiveActionId.Value))
            .GroupBy(nonconformance => nonconformance.CorrectiveActionId!.Value)
            .Select(group => new { CorrectiveActionId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.CorrectiveActionId, row => row.Count, cancellationToken);
        var today = data.Today;
        var summaries = new List<CapaSummaryDto>();
        foreach (var correctiveAction in correctiveActions)
        {
            summaries.Add(new CapaSummaryDto(
                correctiveAction.Id,
                correctiveAction.Number,
                correctiveAction.Type,
                correctiveAction.Title,
                correctiveAction.Status,
                correctiveAction.Owner,
                correctiveAction.DueDate,
                correctiveAction.IsOverdue(today),
                correctiveAction.Actions.Count,
                correctiveAction.Actions.Count(action => action.Status == CapaActionStatus.Open),
                nonconformanceCounts.GetValueOrDefault(correctiveAction.Id),
                correctiveAction.OpenedAtUtc,
                correctiveAction.ClosedAtUtc,
                correctiveAction.Version));
        }
        return summaries;
    }

    private async Task<CapaDetailDto> DetailAsync(CorrectiveAction correctiveAction, CancellationToken cancellationToken)
    {
        var summary = (await SummariesAsync([correctiveAction], cancellationToken))[0];
        var today = data.Today;
        var rootCauses = correctiveAction.RootCauses
            .Select(rootCause => new RootCauseDto(
                rootCause.Id,
                rootCause.Method,
                rootCause.Category,
                rootCause.Description,
                rootCause.WhyChain,
                rootCause.IsConfirmed))
            .ToList();
        var actions = correctiveAction.Actions
            .OrderBy(action => action.Type)
            .ThenBy(action => action.DueDate)
            .Select(action => new CapaActionDto(
                action.Id,
                action.Type,
                action.Description,
                action.Responsible,
                action.DueDate,
                action.Status,
                action.Result,
                action.CompletedBy,
                action.CompletedAtUtc,
                action.Status == CapaActionStatus.Open && action.DueDate is { } dueDate && dueDate < today))
            .ToList();
        var nonconformances = await Db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => nonconformance.CorrectiveActionId == correctiveAction.Id)
            .OrderBy(nonconformance => nonconformance.ReportedAtUtc)
            .ToListAsync(cancellationToken);
        var nonconformanceSummaries = await data.NonconformanceSummariesAsync(nonconformances, cancellationToken);
        return new CapaDetailDto(
            summary,
            correctiveAction.Source,
            correctiveAction.PlantId,
            correctiveAction.OpenedBy,
            correctiveAction.TeamMembers,
            correctiveAction.ProblemStatement,
            correctiveAction.ContainmentSummary,
            correctiveAction.RootCauseSummary,
            correctiveAction.PreventRecurrence,
            correctiveAction.EffectivenessEvidence,
            correctiveAction.VerifiedBy,
            correctiveAction.VerifiedAtUtc,
            correctiveAction.CancelReason,
            rootCauses,
            actions,
            nonconformanceSummaries);
    }
}
