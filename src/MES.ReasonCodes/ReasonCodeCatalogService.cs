using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ReasonCodes;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ReasonCodes;

public interface IReasonCodeCatalogService
{
    Task<PagedResult<ReasonCodeDto>> ListAsync(PageRequest page, ReasonCodeFilter filter, CancellationToken cancellationToken = default);

    /// <summary>The active codes a picker offers in one context, with the name in the person's language and the path through the hierarchy.</summary>
    Task<IReadOnlyList<ReasonCodeChoiceDto>> ChoicesAsync(ReasonContext context, string? culture, CancellationToken cancellationToken = default);

    Task<ReasonCodeDto> GetAsync(Guid reasonCodeId, CancellationToken cancellationToken = default);
    Task<ReasonCodeDto> CreateAsync(CreateReasonCodeRequest request, CancellationToken cancellationToken = default);
    Task<ReasonCodeDto> UpdateAsync(Guid reasonCodeId, UpdateReasonCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Retires a code (it is not offered any more, recorded events keep it) or brings it back.</summary>
    Task<ReasonCodeDto> SetActiveAsync(Guid reasonCodeId, bool isActive, CancellationToken cancellationToken = default);

    Task<ReasonCodeDto> SetTranslationAsync(Guid reasonCodeId, ReasonCodeTranslationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Loads the starter catalog; codes that already exist are left as they are.</summary>
    Task<SeedDefaultsResult> SeedDefaultsAsync(CancellationToken cancellationToken = default);
}

/// <summary>Maintenance of the shared reason catalog (reasoncodes.manage) and the lookup for pickers (reasoncodes.read).</summary>
internal sealed class ReasonCodeCatalogService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IReasonCodeCatalogService
{
    public async Task<PagedResult<ReasonCodeDto>> ListAsync(
        PageRequest page,
        ReasonCodeFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var reasonCodes = db.ReasonCodes.AsNoTracking().Include(reasonCode => reasonCode.Translations).AsQueryable();
        if (filter.Category is { } category)
        {
            reasonCodes = reasonCodes.Where(reasonCode => reasonCode.Category == category);
        }
        if (filter.ActiveOnly)
        {
            reasonCodes = reasonCodes.Where(reasonCode => reasonCode.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            reasonCodes = reasonCodes.Where(reasonCode =>
                EF.Functions.Like(reasonCode.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(reasonCode.Name.ToUpper(), pattern, "\\"));
        }
        List<ReasonCode> matching;
        if (filter.Context is { } context)
        {
            // The context list is a text column; the catalog is small, so the filter runs after loading.
            var candidates = await reasonCodes.OrderBy(reasonCode => reasonCode.Category).ThenBy(reasonCode => reasonCode.Code).ToListAsync(cancellationToken);
            matching = candidates.Where(reasonCode => reasonCode.AppliesTo(context)).ToList();
        }
        else
        {
            matching = await reasonCodes.OrderBy(reasonCode => reasonCode.Category).ThenBy(reasonCode => reasonCode.Code).ToListAsync(cancellationToken);
        }
        var totalCount = matching.Count;
        var pageOfCodes = matching.Skip(page.Skip).Take(page.SafePageSize).ToList();
        var dtos = await ToDtosAsync(pageOfCodes, filter.Culture, cancellationToken);
        return new PagedResult<ReasonCodeDto>(dtos, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<IReadOnlyList<ReasonCodeChoiceDto>> ChoicesAsync(
        ReasonContext context,
        string? culture,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var everyCode = await db.ReasonCodes.AsNoTracking().Include(reasonCode => reasonCode.Translations).ToListAsync(cancellationToken);
        var byId = everyCode.ToDictionary(reasonCode => reasonCode.Id);
        var choices = new List<ReasonCodeChoiceDto>();
        foreach (var reasonCode in everyCode.Where(reasonCode => reasonCode.IsActive && reasonCode.AppliesTo(context)))
        {
            choices.Add(new ReasonCodeChoiceDto(
                reasonCode.Id,
                reasonCode.Code,
                reasonCode.NameFor(culture),
                PathOf(reasonCode, byId, culture),
                reasonCode.Category,
                reasonCode.RequiresComment,
                reasonCode.QualityAction != ReasonQualityAction.None));
        }
        return choices.OrderBy(choice => choice.Path, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task<ReasonCodeDto> GetAsync(Guid reasonCodeId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Read, cancellationToken);
        var reasonCode = await LoadAsync(reasonCodeId, track: false, cancellationToken);
        return (await ToDtosAsync([reasonCode], null, cancellationToken))[0];
    }

    public async Task<ReasonCodeDto> CreateAsync(CreateReasonCodeRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var reasonCode = new ReasonCode(request.Code, request.Name, request.Category, request.Contexts ?? [], request.ParentId);
        reasonCode.Update(
            request.Name,
            request.Category,
            request.Contexts ?? [],
            request.Description,
            request.Severity,
            request.RequiresComment,
            request.ParentId);
        await EnsureParentAsync(reasonCode, request.ParentId, cancellationToken);
        await EnsureDefectCodeAsync(request.QualityDefectCodeId, cancellationToken);
        reasonCode.SetQualityRule(request.QualityAction, request.QualityDefectCodeId, request.QualityMinimumQuantity);
        var codeInUse = await db.ReasonCodes.AnyAsync(existing => existing.Code == reasonCode.Code, cancellationToken);
        if (codeInUse)
        {
            throw new ConflictException($"Reason code {reasonCode.Code} already exists.");
        }
        db.ReasonCodes.Add(reasonCode);
        audit.Record(AuditAction.Created, nameof(ReasonCode), reasonCode.Id.ToString(), $"Reason code {reasonCode.Code} created ({reasonCode.Category})");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([reasonCode], null, cancellationToken))[0];
    }

    public async Task<ReasonCodeDto> UpdateAsync(
        Guid reasonCodeId,
        UpdateReasonCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var reasonCode = await LoadAsync(reasonCodeId, track: true, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            db.ExpectVersion(reasonCode, expectedVersion);
        }
        await EnsureParentAsync(reasonCode, request.ParentId, cancellationToken);
        await EnsureDefectCodeAsync(request.QualityDefectCodeId, cancellationToken);
        reasonCode.Update(
            request.Name,
            request.Category,
            request.Contexts ?? [],
            request.Description,
            request.Severity,
            request.RequiresComment,
            request.ParentId);
        reasonCode.SetQualityRule(request.QualityAction, request.QualityDefectCodeId, request.QualityMinimumQuantity);
        audit.Record(AuditAction.Updated, nameof(ReasonCode), reasonCode.Id.ToString(), $"Reason code {reasonCode.Code} changed");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([reasonCode], null, cancellationToken))[0];
    }

    public async Task<ReasonCodeDto> SetActiveAsync(Guid reasonCodeId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var reasonCode = await LoadAsync(reasonCodeId, track: true, cancellationToken);
        if (isActive)
        {
            reasonCode.Reactivate();
        }
        else
        {
            reasonCode.Retire(clock.UtcNow);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(ReasonCode),
            reasonCode.Id.ToString(),
            isActive ? $"Reason code {reasonCode.Code} reactivated" : $"Reason code {reasonCode.Code} retired");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([reasonCode], null, cancellationToken))[0];
    }

    public async Task<ReasonCodeDto> SetTranslationAsync(
        Guid reasonCodeId,
        ReasonCodeTranslationRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var reasonCode = await LoadAsync(reasonCodeId, track: true, cancellationToken);
        reasonCode.SetTranslation(request.Culture, request.Name, request.Description);
        audit.Record(
            AuditAction.Updated,
            nameof(ReasonCode),
            reasonCode.Id.ToString(),
            $"Reason code {reasonCode.Code}: translation '{request.Culture}' set");
        await db.SaveChangesAsync(cancellationToken);
        return (await ToDtosAsync([reasonCode], null, cancellationToken))[0];
    }

    public async Task<SeedDefaultsResult> SeedDefaultsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var created = await ReasonCodeSeeding.AddMissingDefaultsAsync(db, cancellationToken);
        var alreadyThere = ReasonCodeDefaults.Specifications.Count - created;
        if (created > 0)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ReasonCode),
                "defaults",
                $"Starter reason catalog loaded ({created} codes created)");
            await db.SaveChangesAsync(cancellationToken);
        }
        return new SeedDefaultsResult(created, alreadyThere);
    }

    private async Task<ReasonCode> LoadAsync(Guid reasonCodeId, bool track, CancellationToken cancellationToken)
    {
        var reasonCodes = db.ReasonCodes.Include(reasonCode => reasonCode.Translations).AsQueryable();
        if (!track)
        {
            reasonCodes = reasonCodes.AsNoTracking();
        }
        return await reasonCodes.FirstOrDefaultAsync(existing => existing.Id == reasonCodeId, cancellationToken)
            ?? throw new NotFoundException("Reason code", reasonCodeId);
    }

    private async Task EnsureParentAsync(ReasonCode reasonCode, Guid? parentId, CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }
        var parentIds = await db.ReasonCodes
            .AsNoTracking()
            .Select(existing => new { existing.Id, existing.ParentId })
            .ToDictionaryAsync(existing => existing.Id, existing => existing.ParentId, cancellationToken);
        if (!parentIds.ContainsKey(parentId.Value))
        {
            throw new ValidationFailedException("parentId", "Parent reason code not found.");
        }
        // Walk up from the new parent: a code must never be its own ancestor.
        var current = parentId;
        var steps = 0;
        while (current is { } currentId && steps++ < 100)
        {
            if (currentId == reasonCode.Id)
            {
                throw new ValidationFailedException("parentId", "A reason code cannot be placed below itself.");
            }
            current = parentIds.GetValueOrDefault(currentId);
        }
    }

    private async Task EnsureDefectCodeAsync(Guid? defectCodeId, CancellationToken cancellationToken)
    {
        if (defectCodeId is not { } id)
        {
            return;
        }
        var exists = await db.DefectCodes.AnyAsync(defectCode => defectCode.Id == id, cancellationToken);
        if (!exists)
        {
            throw new ValidationFailedException("qualityDefectCodeId", "Defect code not found.");
        }
    }

    private async Task<IReadOnlyList<ReasonCodeDto>> ToDtosAsync(
        IReadOnlyList<ReasonCode> reasonCodes,
        string? culture,
        CancellationToken cancellationToken)
    {
        var ids = reasonCodes.Select(reasonCode => reasonCode.Id).ToList();
        var parentIds = reasonCodes.Where(reasonCode => reasonCode.ParentId != null).Select(reasonCode => reasonCode.ParentId!.Value).Distinct().ToList();
        var parentCodes = await db.ReasonCodes
            .AsNoTracking()
            .Where(parent => parentIds.Contains(parent.Id))
            .ToDictionaryAsync(parent => parent.Id, parent => parent.Code, cancellationToken);
        var usageCounts = await db.ReasonCodeUsages
            .AsNoTracking()
            .Where(usage => ids.Contains(usage.ReasonCodeId))
            .GroupBy(usage => usage.ReasonCodeId)
            .Select(group => new { ReasonCodeId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.ReasonCodeId, group => group.Count, cancellationToken);
        return reasonCodes.Select(reasonCode => new ReasonCodeDto(
            reasonCode.Id,
            reasonCode.Code,
            reasonCode.NameFor(culture),
            reasonCode.DescriptionFor(culture),
            reasonCode.Category,
            reasonCode.ParentId,
            reasonCode.ParentId is { } parentId ? parentCodes.GetValueOrDefault(parentId) : null,
            reasonCode.Contexts,
            reasonCode.Severity,
            reasonCode.RequiresComment,
            reasonCode.IsActive,
            reasonCode.RetiredAtUtc,
            reasonCode.QualityAction,
            reasonCode.QualityDefectCodeId,
            reasonCode.QualityMinimumQuantity,
            reasonCode.Translations
                .OrderBy(translation => translation.Culture)
                .Select(translation => new ReasonCodeTranslationDto(translation.Culture, translation.Name, translation.Description))
                .ToList(),
            usageCounts.GetValueOrDefault(reasonCode.Id),
            reasonCode.Version)).ToList();
    }

    private static string PathOf(ReasonCode reasonCode, IReadOnlyDictionary<Guid, ReasonCode> byId, string? culture)
    {
        var names = new List<string> { reasonCode.NameFor(culture) };
        var current = reasonCode;
        var steps = 0;
        while (current.ParentId is { } parentId && byId.TryGetValue(parentId, out var parent) && steps++ < 20)
        {
            names.Insert(0, parent.NameFor(culture));
            current = parent;
        }
        return string.Join(" › ", names);
    }
}
