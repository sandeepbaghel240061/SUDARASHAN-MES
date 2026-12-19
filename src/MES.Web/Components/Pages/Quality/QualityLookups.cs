using MES.Application.MasterData;
using MES.Quality;
using MES.Shared.Paging;
using MES.Warehouse;
using MES.Web.Services;

namespace MES.Web.Components.Pages.Quality;

/// <summary>Lookups shared by the quality pages (material, supplier, unit, defect code and sampling plan pickers).</summary>
public static class QualityLookups
{
    private const int SearchResultSize = 25;

    public static async Task<IEnumerable<MaterialOptionDto>> SearchMaterialsAsync(
        this Backend backend,
        string? text,
        CancellationToken cancellationToken)
    {
        var (_, materials) = await backend.TryAsync<IInventoryService, IReadOnlyList<MaterialOptionDto>>(
            inventoryService => inventoryService.MaterialOptionsAsync(text, cancellationToken));
        return materials ?? [];
    }

    public static async Task<IEnumerable<PartnerDto>> SearchSuppliersAsync(
        this Backend backend,
        string? text,
        CancellationToken cancellationToken)
    {
        var pageRequest = new PageRequest(1, SearchResultSize, text, IncludeInactive: false);
        var (_, suppliers) = await backend.TryAsync<IReferenceDataService, PagedResult<PartnerDto>>(
            referenceDataService => referenceDataService.ListPartnersAsync(PartnerKind.Supplier, pageRequest, cancellationToken));
        if (suppliers is null)
        {
            return [];
        }
        return suppliers.Items;
    }

    public static async Task<IReadOnlyList<UomDto>> UnitsAsync(this Backend backend)
    {
        var pageRequest = new PageRequest(1, 500, null, IncludeInactive: false);
        var (_, units) = await backend.TryAsync<IUomService, PagedResult<UomDto>>(
            uomService => uomService.ListAsync(pageRequest));
        if (units is null)
        {
            return [];
        }
        return units.Items;
    }

    public static async Task<IReadOnlyList<DefectCodeDto>> ActiveDefectCodesAsync(this Backend backend)
    {
        var (_, defectCodes) = await backend.TryAsync<IQualitySetupService, IReadOnlyList<DefectCodeDto>>(
            setupService => setupService.DefectCodesAsync(includeInactive: false));
        return defectCodes ?? [];
    }

    public static async Task<IReadOnlyList<SamplingPlanDto>> ActiveSamplingPlansAsync(this Backend backend)
    {
        var (_, samplingPlans) = await backend.TryAsync<IQualitySetupService, IReadOnlyList<SamplingPlanDto>>(
            setupService => setupService.SamplingPlansAsync(includeInactive: false));
        return samplingPlans ?? [];
    }

    /// <summary>Formats a specification such as "10 (9.5 … 10.5) mm".</summary>
    public static string Specification(decimal? nominalValue, decimal? lowerLimit, decimal? upperLimit, string? unitCode)
    {
        if (nominalValue is null && lowerLimit is null && upperLimit is null)
        {
            return "";
        }
        var nominalText = nominalValue?.ToString("0.######") ?? "";
        var lowerText = lowerLimit?.ToString("0.######") ?? "–";
        var upperText = upperLimit?.ToString("0.######") ?? "–";
        return $"{nominalText} ({lowerText} … {upperText}) {unitCode}".Trim();
    }

    public static string Number(decimal? value)
    {
        return value?.ToString("0.######") ?? "";
    }
}
