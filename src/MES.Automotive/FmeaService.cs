using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Automotive;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Automotive;

public interface IFmeaService
{
    Task<PagedResult<FmeaStudySummaryDto>> ListAsync(
        PageRequest page,
        FmeaType? type,
        FmeaStatus? status,
        CancellationToken cancellationToken = default);

    Task<FmeaStudyDto> GetAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> CreateAsync(FmeaStudyRequest request, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> UpdateHeaderAsync(Guid fmeaStudyId, FmeaHeaderRequest request, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> AddLineAsync(Guid fmeaStudyId, FmeaLineRequest request, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> UpdateLineAsync(Guid fmeaStudyId, Guid lineId, FmeaLineRequest request, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> RemoveLineAsync(Guid fmeaStudyId, Guid lineId, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> PlanActionAsync(Guid fmeaStudyId, Guid lineId, FmeaPlanActionRequest request, CancellationToken cancellationToken = default);
    Task<FmeaStudyDto> CompleteActionAsync(Guid fmeaStudyId, Guid lineId, FmeaCompleteActionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Releases the study (automotive.approve). Every high-priority line needs an action first.</summary>
    Task<FmeaStudyDto> ReleaseAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default);

    Task<FmeaStudyDto> MakeObsoleteAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default);
}

/// <summary>Design and process FMEA studies with risk ratings, actions and release.</summary>
internal sealed class FmeaService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IFmeaService
{
    public async Task<PagedResult<FmeaStudySummaryDto>> ListAsync(
        PageRequest page,
        FmeaType? type,
        FmeaStatus? status,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Read, cancellationToken);
        var studies = db.FmeaStudies.AsNoTracking().Include(study => study.Lines).AsQueryable();
        if (type is { } studyType)
        {
            studies = studies.Where(study => study.Type == studyType);
        }
        if (status is { } studyStatus)
        {
            studies = studies.Where(study => study.Status == studyStatus);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            studies = studies.Where(study => EF.Functions.Like(study.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(study.Name.ToUpper(), pattern, "\\"));
        }
        var totalCount = await studies.CountAsync(cancellationToken);
        var pageOfStudies = await studies
            .OrderBy(study => study.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = new List<FmeaStudySummaryDto>();
        foreach (var study in pageOfStudies)
        {
            summaries.Add(await SummaryAsync(study, cancellationToken));
        }
        return new PagedResult<FmeaStudySummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<FmeaStudyDto> GetAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Read, cancellationToken);
        var study = await db.FmeaStudies
            .AsNoTracking()
            .Include(existing => existing.Lines)
            .FirstOrDefaultAsync(existing => existing.Id == fmeaStudyId, cancellationToken)
            ?? throw new NotFoundException("FMEA", fmeaStudyId);
        return await DetailAsync(study, cancellationToken);
    }

    public async Task<FmeaStudyDto> CreateAsync(FmeaStudyRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Automotive.Manage, cancellationToken);
        var study = new FmeaStudy(request.Code, request.Name, request.Type, request.ProductId, request.Team, request.Description);
        if (request.ProductId is { } productId && !await db.Products.AnyAsync(product => product.Id == productId, cancellationToken))
        {
            throw new ValidationFailedException("productId", "Product not found.");
        }
        if (await db.FmeaStudies.AnyAsync(existing => existing.Code == study.Code, cancellationToken))
        {
            throw new ConflictException($"FMEA '{study.Code}' already exists.");
        }
        db.FmeaStudies.Add(study);
        audit.Record(AuditAction.Created, nameof(FmeaStudy), study.Id.ToString(), $"Created {study.Type} FMEA {study.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(study, cancellationToken);
    }

    public Task<FmeaStudyDto> UpdateHeaderAsync(Guid fmeaStudyId, FmeaHeaderRequest request, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.UpdateHeader(request.Name, request.Team, request.Description),
            null,
            cancellationToken);
    }

    public Task<FmeaStudyDto> AddLineAsync(Guid fmeaStudyId, FmeaLineRequest request, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.AddLine(ToData(request)),
            "Added a line",
            cancellationToken);
    }

    public Task<FmeaStudyDto> UpdateLineAsync(
        Guid fmeaStudyId,
        Guid lineId,
        FmeaLineRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.UpdateLine(lineId, ToData(request)),
            null,
            cancellationToken);
    }

    public Task<FmeaStudyDto> RemoveLineAsync(Guid fmeaStudyId, Guid lineId, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.RemoveLine(lineId),
            "Removed a line",
            cancellationToken);
    }

    public Task<FmeaStudyDto> PlanActionAsync(
        Guid fmeaStudyId,
        Guid lineId,
        FmeaPlanActionRequest request,
        CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.PlanAction(lineId, request.RecommendedAction, request.Responsible, request.TargetDate),
            "Planned an action",
            cancellationToken);
    }

    public Task<FmeaStudyDto> CompleteActionAsync(
        Guid fmeaStudyId,
        Guid lineId,
        FmeaCompleteActionRequest request,
        CancellationToken cancellationToken = default)
    {
        var completedOn = request.CompletedOn ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Manage,
            study => study.CompleteAction(
                lineId,
                request.ActionTaken,
                completedOn,
                request.NewSeverity,
                request.NewOccurrence,
                request.NewDetection),
            "Completed an action",
            cancellationToken);
    }

    public Task<FmeaStudyDto> ReleaseAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Approve,
            study => study.Release(clock.UtcNow, guard.ActorName),
            "Released",
            cancellationToken,
            AuditAction.BusinessEvent);
    }

    public Task<FmeaStudyDto> MakeObsoleteAsync(Guid fmeaStudyId, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            fmeaStudyId,
            Permissions.Automotive.Approve,
            study => study.MakeObsolete(),
            "Made obsolete",
            cancellationToken,
            AuditAction.BusinessEvent);
    }

    private async Task<FmeaStudyDto> ChangeAsync(
        Guid fmeaStudyId,
        string permission,
        Action<FmeaStudy> change,
        string? auditDescription,
        CancellationToken cancellationToken,
        AuditAction auditAction = AuditAction.Updated)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var study = await db.FmeaStudies
            .Include(existing => existing.Lines)
            .FirstOrDefaultAsync(existing => existing.Id == fmeaStudyId, cancellationToken)
            ?? throw new NotFoundException("FMEA", fmeaStudyId);
        change(study);
        if (auditDescription is not null)
        {
            audit.Record(auditAction, nameof(FmeaStudy), study.Id.ToString(), $"FMEA {study.Code}: {auditDescription}");
        }
        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(study, cancellationToken);
    }

    private static FmeaLineData ToData(FmeaLineRequest request)
    {
        return new FmeaLineData(
            request.ItemOrStep,
            request.FunctionOrRequirement,
            request.FailureMode,
            request.Effect,
            request.Cause,
            request.Severity,
            request.Occurrence,
            request.Detection,
            request.PreventionControl,
            request.DetectionControl,
            request.SpecialCharacteristic);
    }

    private async Task<FmeaStudySummaryDto> SummaryAsync(FmeaStudy study, CancellationToken cancellationToken)
    {
        string? productCode = null;
        if (study.ProductId is { } productId)
        {
            productCode = await db.Products
                .AsNoTracking()
                .Where(product => product.Id == productId)
                .Select(product => product.Code)
                .FirstOrDefaultAsync(cancellationToken);
        }
        return new FmeaStudySummaryDto(
            study.Id,
            study.Code,
            study.Name,
            study.Type,
            study.Status,
            study.Revision,
            study.ProductId,
            productCode,
            study.Lines.Count,
            study.Lines.Count(line => line.RemainingPriority == ActionPriority.High),
            study.Lines.Count == 0 ? 0 : study.Lines.Max(line => line.RemainingRpn),
            study.ReleasedBy,
            study.ReleasedAtUtc);
    }

    private async Task<FmeaStudyDto> DetailAsync(FmeaStudy study, CancellationToken cancellationToken)
    {
        var lines = study.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line => new FmeaLineDto(
                line.Id,
                line.LineNumber,
                line.ItemOrStep,
                line.FunctionOrRequirement,
                line.FailureMode,
                line.Effect,
                line.Cause,
                line.Severity,
                line.Occurrence,
                line.Detection,
                line.Rpn,
                line.Priority,
                line.PreventionControl,
                line.DetectionControl,
                line.SpecialCharacteristic,
                line.RecommendedAction,
                line.Responsible,
                line.TargetDate,
                line.ActionTaken,
                line.ActionCompletedOn,
                line.NewSeverity,
                line.NewOccurrence,
                line.NewDetection,
                line.RemainingRpn,
                line.RemainingPriority))
            .ToList();
        return new FmeaStudyDto(
            await SummaryAsync(study, cancellationToken),
            study.Team,
            study.Description,
            lines,
            study.Version);
    }
}
