using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Quality;
using MES.Domain.SupplierQuality;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.SupplierQuality;

public interface ISupplierQualityService
{
    Task<ScarDto> CreateScarAsync(CreateScarRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ScarDto>> ListScarsAsync(PageRequest page, ScarFilter filter, CancellationToken cancellationToken = default);
    Task<ScarDto> GetScarAsync(Guid scarId, CancellationToken cancellationToken = default);
    Task<ScarDto> RecordResponseAsync(Guid scarId, RecordScarResponseRequest request, CancellationToken cancellationToken = default);
    Task<ScarDto> CloseScarAsync(Guid scarId, CloseScarRequest request, CancellationToken cancellationToken = default);
    Task<ScarDto> CancelScarAsync(Guid scarId, CancelScarRequest request, CancellationToken cancellationToken = default);
    Task<SupplierScorecardDto> ScorecardAsync(string supplierCode, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SupplierScorecardDto>> ScorecardsAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
}

internal sealed class SupplierQualityService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : ISupplierQualityService
{
    public async Task<ScarDto> CreateScarAsync(CreateScarRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Manage, cancellationToken);
        var supplierCode = (request.SupplierCode ?? string.Empty).Trim().ToUpperInvariant();
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == supplierCode, cancellationToken)
            ?? throw new ValidationFailedException("supplierCode", $"Supplier {supplierCode} does not exist.");
        if (request.NonconformanceId is { } nonconformanceId
            && !await db.Nonconformances.AnyAsync(existing => existing.Id == nonconformanceId, cancellationToken))
        {
            throw new ValidationFailedException("nonconformanceId", "The nonconformance does not exist.");
        }
        var now = clock.UtcNow;
        var number = await DocumentNumbering.NextAsync(
            "SCAR", now, db.SupplierCorrectiveActions.IgnoreQueryFilters().Select(existing => existing.Number),
            db.SupplierCorrectiveActions.Local.Select(existing => existing.Number), cancellationToken);
        var scar = new SupplierCorrectiveAction(number, supplier.Id, supplier.Code, request.NonconformanceId, request.Title, request.Description, request.DueAtUtc, now, guard.ActorName);
        db.SupplierCorrectiveActions.Add(scar);
        audit.Record(AuditAction.BusinessEvent, nameof(SupplierCorrectiveAction), scar.Id.ToString(), $"SCAR {number} sent to supplier {supplier.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scar, now);
    }

    public async Task<PagedResult<ScarDto>> ListScarsAsync(PageRequest page, ScarFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Read, cancellationToken);
        var now = clock.UtcNow;
        var scars = db.SupplierCorrectiveActions.AsNoTracking();
        if (filter.Status is { } status)
        {
            scars = scars.Where(scar => scar.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.SupplierCode))
        {
            var code = filter.SupplierCode.Trim().ToUpperInvariant();
            scars = scars.Where(scar => scar.SupplierCode == code);
        }
        if (filter.Overdue == true)
        {
            scars = scars.Where(scar => scar.Status == SupplierCorrectiveActionStatus.Open && scar.DueAtUtc < now);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            scars = scars.Where(scar => EF.Functions.Like(scar.Number.ToUpper(), pattern, "\\") || EF.Functions.Like(scar.Title.ToUpper(), pattern, "\\"));
        }
        var total = await scars.CountAsync(cancellationToken);
        var pageOfScars = await scars.OrderByDescending(scar => scar.RequestedAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<ScarDto>(pageOfScars.Select(scar => ToDto(scar, now)).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<ScarDto> GetScarAsync(Guid scarId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Read, cancellationToken);
        return ToDto(await LoadScarAsync(scarId, cancellationToken), clock.UtcNow);
    }

    public async Task<ScarDto> RecordResponseAsync(Guid scarId, RecordScarResponseRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Manage, cancellationToken);
        var scar = await LoadScarAsync(scarId, cancellationToken);
        scar.RecordResponse(request.RootCause, request.SupplierAction, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(SupplierCorrectiveAction), scar.Id.ToString(), $"SCAR {scar.Number}: supplier response recorded");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scar, clock.UtcNow);
    }

    public async Task<ScarDto> CloseScarAsync(Guid scarId, CloseScarRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Manage, cancellationToken);
        var scar = await LoadScarAsync(scarId, cancellationToken);
        scar.Close(request.WasEffective, request.Comment, clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(SupplierCorrectiveAction), scar.Id.ToString(), $"SCAR {scar.Number} closed ({(request.WasEffective ? "effective" : "not effective")})");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scar, clock.UtcNow);
    }

    public async Task<ScarDto> CancelScarAsync(Guid scarId, CancelScarRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Manage, cancellationToken);
        var scar = await LoadScarAsync(scarId, cancellationToken);
        scar.Cancel(request.Reason, clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(SupplierCorrectiveAction), scar.Id.ToString(), $"SCAR {scar.Number} cancelled");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scar, clock.UtcNow);
    }

    public async Task<SupplierScorecardDto> ScorecardAsync(string supplierCode, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Read, cancellationToken);
        var code = (supplierCode ?? string.Empty).Trim().ToUpperInvariant();
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == code, cancellationToken)
            ?? throw new NotFoundException("Supplier", code);
        var (periodStart, periodEnd) = Period(fromUtc, toUtc);
        return await BuildScorecardAsync(supplier.Id, supplier.Code, supplier.Name, periodStart, periodEnd, cancellationToken);
    }

    public async Task<IReadOnlyList<SupplierScorecardDto>> ScorecardsAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.SupplierQuality.Read, cancellationToken);
        var (periodStart, periodEnd) = Period(fromUtc, toUtc);
        var suppliers = await db.Suppliers.AsNoTracking().OrderBy(supplier => supplier.Code).Select(supplier => new { supplier.Id, supplier.Code, supplier.Name }).ToListAsync(cancellationToken);
        var scorecards = new List<SupplierScorecardDto>();
        foreach (var supplier in suppliers)
        {
            scorecards.Add(await BuildScorecardAsync(supplier.Id, supplier.Code, supplier.Name, periodStart, periodEnd, cancellationToken));
        }
        return scorecards.OrderBy(scorecard => scorecard.Score).ThenBy(scorecard => scorecard.SupplierCode).ToList();
    }

    private async Task<SupplierScorecardDto> BuildScorecardAsync(Guid supplierId, string supplierCode, string supplierName, DateTimeOffset periodStart, DateTimeOffset periodEnd, CancellationToken cancellationToken)
    {
        var decisions = await db.InspectionLots.AsNoTracking()
            .Where(lot => lot.SupplierId == supplierId && lot.Decision != null && lot.DecidedAtUtc > periodStart && lot.DecidedAtUtc <= periodEnd)
            .Select(lot => lot.Decision!.Value)
            .ToListAsync(cancellationToken);
        var accepted = decisions.Count(decision => decision == UsageDecision.Accept);
        var acceptedWithDeviation = decisions.Count(decision => decision == UsageDecision.AcceptWithDeviation);
        var rejected = decisions.Count(decision => decision == UsageDecision.Reject);
        var nonconformances = await db.Nonconformances.AsNoTracking()
            .CountAsync(report => report.SupplierId == supplierId && report.ReportedAtUtc > periodStart && report.ReportedAtUtc <= periodEnd, cancellationToken);
        var now = clock.UtcNow;
        var openScars = await db.SupplierCorrectiveActions.AsNoTracking()
            .Where(scar => scar.SupplierId == supplierId && (scar.Status == SupplierCorrectiveActionStatus.Open || scar.Status == SupplierCorrectiveActionStatus.ResponseReceived))
            .Select(scar => new { scar.Status, scar.DueAtUtc })
            .ToListAsync(cancellationToken);
        var overdue = openScars.Count(scar => scar.Status == SupplierCorrectiveActionStatus.Open && scar.DueAtUtc < now);

        var acceptanceRate = SupplierScoring.AcceptanceRatePercent(accepted, acceptedWithDeviation, decisions.Count);
        var score = SupplierScoring.Score(acceptanceRate, overdue);
        return new SupplierScorecardDto(
            supplierCode, supplierName, periodStart, periodEnd, decisions.Count, accepted, acceptedWithDeviation, rejected,
            acceptanceRate, nonconformances, openScars.Count, overdue, score, SupplierScoring.Rating(score));
    }

    private (DateTimeOffset Start, DateTimeOffset End) Period(DateTimeOffset? fromUtc, DateTimeOffset? toUtc)
    {
        var periodEnd = toUtc ?? clock.UtcNow;
        var periodStart = fromUtc ?? periodEnd.AddDays(-365);
        if (periodStart >= periodEnd)
        {
            throw new ValidationFailedException("fromUtc", "The start of the period must be before its end.");
        }
        return (periodStart, periodEnd);
    }

    private async Task<SupplierCorrectiveAction> LoadScarAsync(Guid scarId, CancellationToken cancellationToken)
        => await db.SupplierCorrectiveActions.FirstOrDefaultAsync(existing => existing.Id == scarId, cancellationToken)
            ?? throw new NotFoundException("SupplierCorrectiveAction", scarId);

    private static ScarDto ToDto(SupplierCorrectiveAction scar, DateTimeOffset now) => new(
        scar.Id, scar.Number, scar.SupplierCode, scar.NonconformanceId, scar.Title, scar.Description, scar.Status,
        scar.RequestedAtUtc, scar.RequestedBy, scar.DueAtUtc, scar.IsOverdue(now), scar.RootCause, scar.SupplierAction,
        scar.ResponseReceivedAtUtc, scar.WasEffective, scar.ClosingComment, scar.ClosedAtUtc);
}

/// <summary>The scorecard rules, kept apart so they can be tested without a database.</summary>
public static class SupplierScoring
{
    /// <summary>Accepted lots count fully, lots accepted with deviation half. No decided lots counts as 100.</summary>
    public static decimal AcceptanceRatePercent(int accepted, int acceptedWithDeviation, int decided)
        => decided == 0 ? 100m : Math.Round((accepted + 0.5m * acceptedWithDeviation) * 100m / decided, 1);

    /// <summary>Acceptance rate minus 5 points per overdue corrective action, not below 0.</summary>
    public static decimal Score(decimal acceptanceRatePercent, int overdueCorrectiveActions)
        => Math.Max(0m, acceptanceRatePercent - 5m * overdueCorrectiveActions);

    public static string Rating(decimal score) => score switch
    {
        >= 95m => "A",
        >= 85m => "B",
        >= 70m => "C",
        _ => "D",
    };
}
