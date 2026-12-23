using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.ReasonCodes;

public interface IReasonAnalysisService
{
    /// <summary>Recorded reasons, newest first, from the live and (for older periods) the historical database.</summary>
    Task<PagedResult<ReasonUsageDto>> UsagesAsync(PageRequest page, ReasonUsageFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Pareto of reasons across modules by occurrences, quantity or minutes, with the quality cases they raised.</summary>
    Task<ParetoDto> ParetoAsync(ParetoRequest request, CancellationToken cancellationToken = default);

    /// <summary>How each module uses the catalog in a period.</summary>
    Task<IReadOnlyList<ContextSummaryDto>> ContextSummaryAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads recorded reasons for analysis (reasoncodes.read). Recent rows come from the live database (PDS); when the
/// period reaches back past the live window and a historical database (ODS) exists, its rows are added.
/// </summary>
internal sealed class ReasonAnalysisService(
    IApplicationDbContext db,
    IAccessGuard guard,
    ICurrentUser currentUser,
    IReasonCodeHistoryArchive archive,
    IClock clock,
    IOptions<ReasonCodeOptions> options) : IReasonAnalysisService
{
    private const int ArchiveRowLimit = 50000;

    public async Task<PagedResult<ReasonUsageDto>> UsagesAsync(
        PageRequest page,
        ReasonUsageFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var live = LiveQuery(filter);
        var liveCount = await live.CountAsync(cancellationToken);
        var pageOfLive = await live
            .OrderByDescending(usage => usage.OccurredAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);

        var archived = new List<ArchivedReasonUsage>();
        if (NeedsArchive(filter.FromUtc))
        {
            archived = (await ArchivedRowsAsync(filter, cancellationToken)).ToList();
        }
        var archivedCount = archived.Count;
        var missing = page.SafePageSize - pageOfLive.Count;
        var archivedSkip = Math.Max(0, page.Skip - liveCount);
        var pageOfArchived = missing > 0
            ? archived.Skip(archivedSkip).Take(missing).ToList()
            : [];

        var numbers = await NonconformanceNumbersAsync(
            pageOfLive.Select(usage => usage.NonconformanceId).Concat(pageOfArchived.Select(usage => usage.NonconformanceId)),
            cancellationToken);
        var items = pageOfLive.Select(usage => ToDto(usage, numbers)).ToList();
        items.AddRange(pageOfArchived.Select(usage => ToDto(usage, numbers)));
        return new PagedResult<ReasonUsageDto>(items, liveCount + archivedCount, page.SafePage, page.SafePageSize);
    }

    public async Task<ParetoDto> ParetoAsync(ParetoRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var filter = new ReasonUsageFilter(
            request.Category,
            request.Context,
            null,
            request.PlantId,
            request.MachineId,
            request.MaterialId,
            null,
            null,
            request.FromUtc,
            request.ToUtc);

        var groups = new Dictionary<string, ParetoAccumulator>(StringComparer.OrdinalIgnoreCase);
        var liveUsages = LiveQuery(filter);
        var liveGroups = request.GroupByParent
            ? await liveUsages
                .GroupBy(usage => usage.ParentCode ?? usage.Code)
                .Select(group => new LiveGroup(
                    group.Key,
                    group.Max(usage => usage.Name)!,
                    group.Count(),
                    group.Sum(usage => usage.Quantity ?? 0),
                    group.Sum(usage => usage.Minutes ?? 0),
                    group.Count(usage => usage.NonconformanceId != null)))
                .ToListAsync(cancellationToken)
            : await liveUsages
                .GroupBy(usage => usage.Code)
                .Select(group => new LiveGroup(
                    group.Key,
                    group.Max(usage => usage.Name)!,
                    group.Count(),
                    group.Sum(usage => usage.Quantity ?? 0),
                    group.Sum(usage => usage.Minutes ?? 0),
                    group.Count(usage => usage.NonconformanceId != null)))
                .ToListAsync(cancellationToken);
        foreach (var liveGroup in liveGroups)
        {
            groups[liveGroup.Key] = new ParetoAccumulator
            {
                Name = liveGroup.Name,
                Occurrences = liveGroup.Occurrences,
                Quantity = liveGroup.Quantity,
                Minutes = liveGroup.Minutes,
                QualityCases = liveGroup.QualityCases,
            };
        }

        var includesArchive = false;
        if (NeedsArchive(request.FromUtc))
        {
            var archivedRows = await ArchivedRowsAsync(filter, cancellationToken);
            includesArchive = archive.IsConfigured;
            foreach (var row in archivedRows)
            {
                Add(groups, request.GroupByParent ? row.ParentCode ?? row.Code : row.Code, row.Name, row.Quantity, row.Minutes, row.NonconformanceId is not null);
            }
        }

        if (request.GroupByParent)
        {
            // A group shows the name of the parent code, taken from the catalog.
            var groupCodes = groups.Keys.ToList();
            var names = await db.ReasonCodes
                .AsNoTracking()
                .Where(reasonCode => groupCodes.Contains(reasonCode.Code))
                .ToDictionaryAsync(reasonCode => reasonCode.Code, reasonCode => reasonCode.Name, StringComparer.OrdinalIgnoreCase, cancellationToken);
            foreach (var (code, accumulator) in groups)
            {
                if (names.TryGetValue(code, out var catalogName))
                {
                    accumulator.Name = catalogName;
                }
            }
        }

        decimal ValueOf(ParetoAccumulator accumulator) => request.Measure switch
        {
            ReasonMeasure.Quantity => accumulator.Quantity,
            ReasonMeasure.Minutes => accumulator.Minutes,
            _ => accumulator.Occurrences,
        };

        var ranked = groups
            .Select(pair => (Code: pair.Key, Accumulator: pair.Value, Value: ValueOf(pair.Value)))
            .Where(entry => entry.Value > 0)
            .OrderByDescending(entry => entry.Value)
            .ThenBy(entry => entry.Code)
            .ToList();
        var total = ranked.Sum(entry => entry.Value);
        var totalOccurrences = ranked.Sum(entry => entry.Accumulator.Occurrences);
        var top = request.Top <= 0 ? 20 : Math.Min(request.Top, 200);
        var items = new List<ParetoItemDto>();
        decimal running = 0;
        foreach (var entry in ranked.Take(top))
        {
            running += entry.Value;
            items.Add(new ParetoItemDto(
                entry.Code,
                entry.Accumulator.Name,
                Math.Round(entry.Value, 4),
                total == 0 ? 0 : Math.Round(entry.Value * 100 / total, 1),
                total == 0 ? 0 : Math.Round(running * 100 / total, 1),
                entry.Accumulator.Occurrences,
                entry.Accumulator.QualityCases));
        }
        return new ParetoDto(request.Measure, Math.Round(total, 4), totalOccurrences, includesArchive, items);
    }

    public async Task<IReadOnlyList<ContextSummaryDto>> ContextSummaryAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var filter = new ReasonUsageFilter(null, null, null, null, null, null, null, null, fromUtc, toUtc);
        var rows = await LiveQuery(filter)
            .Select(usage => new
            {
                usage.Context,
                usage.Code,
                usage.Name,
                usage.Quantity,
                usage.Minutes,
                HasQualityCase = usage.NonconformanceId != null,
            })
            .ToListAsync(cancellationToken);
        var combined = rows
            .Select(row => (row.Context, row.Code, row.Name, row.Quantity, row.Minutes, row.HasQualityCase))
            .ToList();
        if (NeedsArchive(fromUtc))
        {
            foreach (var row in await ArchivedRowsAsync(filter, cancellationToken))
            {
                if (Enum.TryParse<ReasonContext>(row.Context, out var archivedContext))
                {
                    combined.Add((archivedContext, row.Code, row.Name, row.Quantity, row.Minutes, row.NonconformanceId is not null));
                }
            }
        }
        var summaries = new List<ContextSummaryDto>();
        foreach (var contextGroup in combined.GroupBy(row => row.Context).OrderBy(group => group.Key))
        {
            var top = contextGroup
                .GroupBy(row => (row.Code, row.Name))
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key.Code)
                .First();
            summaries.Add(new ContextSummaryDto(
                contextGroup.Key,
                ReasonContextInfo.ModuleOf(contextGroup.Key),
                contextGroup.Count(),
                contextGroup.Sum(row => row.Quantity ?? 0),
                contextGroup.Sum(row => row.Minutes ?? 0),
                contextGroup.Count(row => row.HasQualityCase),
                top.Key.Code,
                top.Key.Name));
        }
        return summaries;
    }

    private IQueryable<ReasonCodeUsage> LiveQuery(ReasonUsageFilter filter)
    {
        var usages = db.ReasonCodeUsages.AsNoTracking().AsQueryable();
        if (filter.Category is { } category)
        {
            usages = usages.Where(usage => usage.Category == category);
        }
        if (filter.Context is { } context)
        {
            usages = usages.Where(usage => usage.Context == context);
        }
        if (filter.ReasonCodeId is { } reasonCodeId)
        {
            usages = usages.Where(usage => usage.ReasonCodeId == reasonCodeId);
        }
        if (filter.PlantId is { } plantId)
        {
            usages = usages.Where(usage => usage.PlantId == plantId);
        }
        if (filter.MachineId is { } machineId)
        {
            usages = usages.Where(usage => usage.MachineId == machineId);
        }
        if (filter.MaterialId is { } materialId)
        {
            usages = usages.Where(usage => usage.MaterialId == materialId);
        }
        if (filter.ProductionOrderId is { } productionOrderId)
        {
            usages = usages.Where(usage => usage.ProductionOrderId == productionOrderId);
        }
        if (filter.NonconformanceId is { } nonconformanceId)
        {
            usages = usages.Where(usage => usage.NonconformanceId == nonconformanceId);
        }
        if (filter.OnlyWithQualityCase)
        {
            usages = usages.Where(usage => usage.NonconformanceId != null);
        }
        if (filter.FromUtc is { } fromUtc)
        {
            usages = usages.Where(usage => usage.OccurredAtUtc >= fromUtc);
        }
        if (filter.ToUtc is { } toUtc)
        {
            usages = usages.Where(usage => usage.OccurredAtUtc < toUtc);
        }
        return usages;
    }

    /// <summary>The historical database is asked when the period reaches back past the live window.</summary>
    private bool NeedsArchive(DateTimeOffset? fromUtc)
    {
        if (!archive.IsConfigured)
        {
            return false;
        }
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, options.Value.LiveUsageDays));
        return fromUtc is null || fromUtc < liveCutoff;
    }

    private async Task<IReadOnlyList<ArchivedReasonUsage>> ArchivedRowsAsync(ReasonUsageFilter filter, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is not { } tenantId)
        {
            return [];
        }
        var rows = await archive.UsagesAsync(
            new ReasonUsageHistoryQuery(
                tenantId,
                filter.FromUtc,
                filter.ToUtc,
                filter.Category,
                filter.Context,
                filter.PlantId,
                filter.MachineId,
                filter.MaterialId,
                ArchiveRowLimit),
            cancellationToken);
        // Filters the archive query does not know are applied here.
        return rows
            .Where(row => filter.ReasonCodeId is null || row.ReasonCodeId == filter.ReasonCodeId)
            .Where(row => filter.ProductionOrderId is null || row.ProductionOrderId == filter.ProductionOrderId)
            .Where(row => filter.NonconformanceId is null || row.NonconformanceId == filter.NonconformanceId)
            .Where(row => !filter.OnlyWithQualityCase || row.NonconformanceId is not null)
            .ToList();
    }

    private async Task<Dictionary<Guid, string>> NonconformanceNumbersAsync(
        IEnumerable<Guid?> nonconformanceIds,
        CancellationToken cancellationToken)
    {
        var ids = nonconformanceIds.Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        return await db.Nonconformances
            .AsNoTracking()
            .Where(nonconformance => ids.Contains(nonconformance.Id))
            .ToDictionaryAsync(nonconformance => nonconformance.Id, nonconformance => nonconformance.Number, cancellationToken);
    }

    private static ReasonUsageDto ToDto(ReasonCodeUsage usage, IReadOnlyDictionary<Guid, string> numbers)
    {
        return new ReasonUsageDto(
            usage.Id,
            usage.ReasonCodeId,
            usage.Code,
            usage.Name,
            usage.Category,
            usage.ParentCode,
            usage.Context,
            usage.OccurredAtUtc,
            usage.RecordedBy,
            usage.Comment,
            usage.Quantity,
            usage.Minutes,
            usage.PlantId,
            usage.MaterialId,
            usage.MaterialLotId,
            usage.ProductionOrderId,
            usage.MachineId,
            usage.MaintenanceWorkOrderId,
            usage.NonconformanceId,
            usage.NonconformanceId is { } id ? numbers.GetValueOrDefault(id) : null,
            false);
    }

    private static ReasonUsageDto ToDto(ArchivedReasonUsage usage, IReadOnlyDictionary<Guid, string> numbers)
    {
        Enum.TryParse<ReasonCategory>(usage.Category, out var category);
        Enum.TryParse<ReasonContext>(usage.Context, out var context);
        return new ReasonUsageDto(
            usage.Id,
            usage.ReasonCodeId,
            usage.Code,
            usage.Name,
            category,
            usage.ParentCode,
            context,
            usage.OccurredAtUtc,
            usage.RecordedBy,
            usage.Comment,
            usage.Quantity,
            usage.Minutes,
            usage.PlantId,
            usage.MaterialId,
            usage.MaterialLotId,
            usage.ProductionOrderId,
            usage.MachineId,
            usage.MaintenanceWorkOrderId,
            usage.NonconformanceId,
            usage.NonconformanceId is { } id ? numbers.GetValueOrDefault(id) : null,
            true);
    }

    private static void Add(
        Dictionary<string, ParetoAccumulator> groups,
        string key,
        string name,
        decimal? quantity,
        decimal? minutes,
        bool hasQualityCase)
    {
        if (!groups.TryGetValue(key, out var accumulator))
        {
            accumulator = new ParetoAccumulator { Name = name };
            groups[key] = accumulator;
        }
        accumulator.Occurrences++;
        accumulator.Quantity += quantity ?? 0;
        accumulator.Minutes += minutes ?? 0;
        if (hasQualityCase)
        {
            accumulator.QualityCases++;
        }
    }

    private sealed record LiveGroup(string Key, string Name, int Occurrences, decimal Quantity, decimal Minutes, int QualityCases);

    private sealed class ParetoAccumulator
    {
        public string Name { get; set; } = "";
        public int Occurrences { get; set; }
        public decimal Quantity { get; set; }
        public decimal Minutes { get; set; }
        public int QualityCases { get; set; }
    }
}
