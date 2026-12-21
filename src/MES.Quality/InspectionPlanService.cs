using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Quality;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface IInspectionPlanService
{
    Task<PagedResult<InspectionPlanSummaryDto>> ListAsync(
        PageRequest page,
        InspectionPlanFilter filter,
        CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> GetAsync(Guid planId, CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> CreateAsync(InspectionPlanRequest request, CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> UpdateHeaderAsync(
        Guid planId,
        InspectionPlanHeaderRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> AddCharacteristicAsync(
        Guid planId,
        InspectionCharacteristicRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> UpdateCharacteristicAsync(
        Guid planId,
        Guid characteristicId,
        InspectionCharacteristicRequest request,
        CancellationToken cancellationToken = default);

    Task<InspectionPlanDetailDto> RemoveCharacteristicAsync(
        Guid planId,
        Guid characteristicId,
        CancellationToken cancellationToken = default);

    /// <summary>Releases a draft (quality.decide, not by the person who last changed it); the previous release becomes obsolete.</summary>
    Task<InspectionPlanDetailDto> ReleaseAsync(Guid planId, CancellationToken cancellationToken = default);

    /// <summary>Creates the next draft version from a released or obsolete version.</summary>
    Task<InspectionPlanDetailDto> NewVersionAsync(Guid planId, CancellationToken cancellationToken = default);

    /// <summary>Withdraws a released version without a successor.</summary>
    Task<InspectionPlanDetailDto> MakeObsoleteAsync(Guid planId, CancellationToken cancellationToken = default);
}

/// <summary>Quality plans: which characteristics are inspected for a material, how many units, and with which limits.</summary>
internal sealed class InspectionPlanService(
    QualityData data,
    IAccessGuard guard,
    IAuditTrail audit) : IInspectionPlanService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<InspectionPlanSummaryDto>> ListAsync(
        PageRequest page,
        InspectionPlanFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var plans = Db.InspectionPlans.AsNoTracking();
        if (filter.MaterialId is { } materialId)
        {
            plans = plans.Where(plan => plan.MaterialId == materialId);
        }
        if (filter.InspectionType is { } inspectionType)
        {
            plans = plans.Where(plan => plan.InspectionType == inspectionType);
        }
        if (filter.Status is { } status)
        {
            plans = plans.Where(plan => plan.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            var matchingMaterialIds = Db.Materials
                .Where(material => EF.Functions.Like(material.Code.ToUpper(), pattern, "\\")
                    || EF.Functions.Like(material.Name.ToUpper(), pattern, "\\"))
                .Select(material => material.Id);
            plans = plans.Where(plan => EF.Functions.Like(plan.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(plan.Name.ToUpper(), pattern, "\\")
                || matchingMaterialIds.Contains(plan.MaterialId));
        }
        var totalCount = await plans.CountAsync(cancellationToken);
        var pageOfPlans = await plans
            .Include(plan => plan.Characteristics)
            .OrderBy(plan => plan.Code)
            .ThenByDescending(plan => plan.PlanVersion)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = await SummariesAsync(pageOfPlans, cancellationToken);
        return new PagedResult<InspectionPlanSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<InspectionPlanDetailDto> GetAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var plan = await Db.InspectionPlans
            .AsNoTracking()
            .Include(existing => existing.Characteristics)
            .FirstOrDefaultAsync(existing => existing.Id == planId, cancellationToken)
            ?? throw new NotFoundException("Inspection plan", planId);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> CreateAsync(
        InspectionPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var materialExists = await Db.Materials.AnyAsync(material => material.Id == request.MaterialId, cancellationToken);
        if (!materialExists)
        {
            throw new ValidationFailedException("materialId", "Material not found.");
        }
        if (request.SupplierId is { } supplierId)
        {
            var supplierExists = await Db.Suppliers.AnyAsync(supplier => supplier.Id == supplierId, cancellationToken);
            if (!supplierExists)
            {
                throw new ValidationFailedException("supplierId", "Supplier not found.");
            }
        }
        if (request.PlantId is { } plantId)
        {
            var plantExists = await Db.Plants.AnyAsync(plant => plant.Id == plantId, cancellationToken);
            if (!plantExists)
            {
                throw new ValidationFailedException("plantId", "Plant not found.");
            }
        }
        var plan = new InspectionPlan(
            request.Code,
            1,
            request.Name,
            request.InspectionType,
            request.MaterialId,
            request.SupplierId,
            request.PlantId,
            request.Description,
            guard.ActorName);
        var codeExists = await Db.InspectionPlans.AnyAsync(existing => existing.Code == plan.Code, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Inspection plan {plan.Code} already exists. Create a new version of it instead.");
        }
        Db.InspectionPlans.Add(plan);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> UpdateHeaderAsync(
        Guid planId,
        InspectionPlanHeaderRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(plan, expectedVersion);
        }
        plan.UpdateHeader(request.Name, request.Description, guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> AddCharacteristicAsync(
        Guid planId,
        InspectionCharacteristicRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        await CheckReferencesAsync(request, cancellationToken);
        plan.AddCharacteristic(ToData(request), guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> UpdateCharacteristicAsync(
        Guid planId,
        Guid characteristicId,
        InspectionCharacteristicRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        await CheckReferencesAsync(request, cancellationToken);
        plan.UpdateCharacteristic(characteristicId, ToData(request), guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> RemoveCharacteristicAsync(
        Guid planId,
        Guid characteristicId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        plan.RemoveCharacteristic(characteristicId, guard.ActorName);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> ReleaseAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        var previousReleases = await Db.InspectionPlans
            .Where(existing => existing.Code == plan.Code
                && existing.Id != plan.Id
                && existing.Status == InspectionPlanStatus.Released)
            .ToListAsync(cancellationToken);
        plan.Release(data.Now, guard.ActorName);
        foreach (var previousRelease in previousReleases)
        {
            previousRelease.MakeObsolete();
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InspectionPlan),
            plan.Id.ToString(),
            $"Inspection plan {plan.Code} version {plan.PlanVersion} released"
                + (previousReleases.Count > 0
                    ? $"; version {string.Join(", ", previousReleases.Select(previous => previous.PlanVersion))} now obsolete"
                    : ""));
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> NewVersionAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        var openDraft = await Db.InspectionPlans.AnyAsync(
            existing => existing.Code == plan.Code && existing.Status == InspectionPlanStatus.Draft,
            cancellationToken);
        if (openDraft)
        {
            throw new ConflictException($"Plan {plan.Code} already has a draft version; change that one.");
        }
        var highestVersion = await Db.InspectionPlans
            .Where(existing => existing.Code == plan.Code)
            .MaxAsync(existing => existing.PlanVersion, cancellationToken);
        var newVersion = plan.NewVersion(highestVersion + 1, guard.ActorName);
        Db.InspectionPlans.Add(newVersion);
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(newVersion, cancellationToken);
    }

    public async Task<InspectionPlanDetailDto> MakeObsoleteAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Decide, cancellationToken);
        var plan = await LoadAsync(planId, cancellationToken);
        plan.MakeObsolete();
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(InspectionPlan),
            plan.Id.ToString(),
            $"Inspection plan {plan.Code} version {plan.PlanVersion} made obsolete");
        await Db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(plan, cancellationToken);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<InspectionPlan> LoadAsync(Guid planId, CancellationToken cancellationToken)
    {
        return await Db.InspectionPlans
            .Include(existing => existing.Characteristics)
            .FirstOrDefaultAsync(existing => existing.Id == planId, cancellationToken)
            ?? throw new NotFoundException("Inspection plan", planId);
    }

    private async Task CheckReferencesAsync(InspectionCharacteristicRequest request, CancellationToken cancellationToken)
    {
        if (request.SamplingPlanId is { } samplingPlanId)
        {
            var samplingPlanExists = await Db.SamplingPlans.AnyAsync(
                samplingPlan => samplingPlan.Id == samplingPlanId && samplingPlan.IsActive,
                cancellationToken);
            if (!samplingPlanExists)
            {
                throw new ValidationFailedException("samplingPlanId", "Sampling plan not found or inactive.");
            }
        }
        if (request.UomId is { } uomId)
        {
            var unitExists = await Db.UnitsOfMeasure.AnyAsync(unit => unit.Id == uomId, cancellationToken);
            if (!unitExists)
            {
                throw new ValidationFailedException("uomId", "Unit of measure not found.");
            }
        }
    }

    private static InspectionCharacteristicData ToData(InspectionCharacteristicRequest request)
    {
        return new InspectionCharacteristicData(
            request.Sequence,
            request.Name,
            request.Type,
            request.NominalValue,
            request.LowerLimit,
            request.UpperLimit,
            request.UomId,
            request.SamplingPlanId,
            request.Severity,
            request.IsMandatory,
            request.IsSpcRelevant,
            request.InspectionMethod,
            request.Instructions);
    }

    private async Task<InspectionPlanDetailDto> DetailAsync(InspectionPlan plan, CancellationToken cancellationToken)
    {
        var summary = (await SummariesAsync([plan], cancellationToken))[0];
        var uomIds = plan.Characteristics
            .Where(characteristic => characteristic.UomId is not null)
            .Select(characteristic => characteristic.UomId!.Value)
            .Distinct()
            .ToList();
        var samplingPlanIds = plan.Characteristics
            .Where(characteristic => characteristic.SamplingPlanId is not null)
            .Select(characteristic => characteristic.SamplingPlanId!.Value)
            .Distinct()
            .ToList();
        var uomCodes = await data.UomCodesAsync(uomIds, cancellationToken);
        var samplingPlanCodes = await Db.SamplingPlans
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(samplingPlan => samplingPlanIds.Contains(samplingPlan.Id))
            .ToDictionaryAsync(samplingPlan => samplingPlan.Id, samplingPlan => samplingPlan.Code, cancellationToken);
        var characteristics = new List<InspectionCharacteristicDto>();
        foreach (var characteristic in plan.Characteristics.OrderBy(existing => existing.Sequence))
        {
            characteristics.Add(new InspectionCharacteristicDto(
                characteristic.Id,
                characteristic.Sequence,
                characteristic.Name,
                characteristic.Type,
                characteristic.NominalValue,
                characteristic.LowerLimit,
                characteristic.UpperLimit,
                characteristic.UomId,
                characteristic.UomId is { } uomId ? uomCodes.GetValueOrDefault(uomId) : null,
                characteristic.SamplingPlanId,
                characteristic.SamplingPlanId is { } samplingPlanId ? samplingPlanCodes.GetValueOrDefault(samplingPlanId) : null,
                characteristic.Severity,
                characteristic.IsMandatory,
                characteristic.IsSpcRelevant,
                characteristic.InspectionMethod,
                characteristic.Instructions));
        }
        return new InspectionPlanDetailDto(summary, plan.Description, characteristics);
    }

    private async Task<List<InspectionPlanSummaryDto>> SummariesAsync(
        IReadOnlyList<InspectionPlan> plans,
        CancellationToken cancellationToken)
    {
        var materialIds = plans.Select(plan => plan.MaterialId).Distinct().ToList();
        var supplierIds = plans
            .Where(plan => plan.SupplierId is not null)
            .Select(plan => plan.SupplierId!.Value)
            .Distinct()
            .ToList();
        var plantIds = plans
            .Where(plan => plan.PlantId is not null)
            .Select(plan => plan.PlantId!.Value)
            .Distinct()
            .ToList();
        var materials = await data.MaterialNamesAsync(materialIds, cancellationToken);
        var supplierNames = await data.SupplierNamesAsync(supplierIds, cancellationToken);
        var plantCodes = await Db.Plants
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(plant => plantIds.Contains(plant.Id))
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var summaries = new List<InspectionPlanSummaryDto>();
        foreach (var plan in plans)
        {
            var material = materials[plan.MaterialId];
            summaries.Add(new InspectionPlanSummaryDto(
                plan.Id,
                plan.Code,
                plan.PlanVersion,
                plan.Name,
                plan.InspectionType,
                plan.Status,
                plan.MaterialId,
                material.Code,
                material.Name,
                plan.SupplierId,
                plan.SupplierId is { } supplierId ? supplierNames.GetValueOrDefault(supplierId) : null,
                plan.PlantId,
                plan.PlantId is { } plantId ? plantCodes.GetValueOrDefault(plantId) : null,
                plan.Characteristics.Count,
                plan.LastEditedBy,
                plan.ReleasedBy,
                plan.ReleasedAtUtc,
                plan.Version));
        }
        return summaries;
    }
}
