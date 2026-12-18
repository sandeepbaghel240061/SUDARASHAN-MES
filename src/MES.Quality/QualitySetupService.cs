using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Quality;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

public interface IQualitySetupService
{
    Task<IReadOnlyList<DefectCodeDto>> DefectCodesAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<DefectCodeDto> CreateDefectCodeAsync(DefectCodeRequest request, CancellationToken cancellationToken = default);

    Task<DefectCodeDto> UpdateDefectCodeAsync(Guid defectCodeId, DefectCodeRequest request, CancellationToken cancellationToken = default);

    Task<DefectCodeDto> SetDefectCodeActiveAsync(Guid defectCodeId, bool active, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SamplingPlanDto>> SamplingPlansAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<SamplingPlanDto> CreateSamplingPlanAsync(SamplingPlanRequest request, CancellationToken cancellationToken = default);

    Task<SamplingPlanDto> UpdateSamplingPlanAsync(Guid samplingPlanId, SamplingPlanRequest request, CancellationToken cancellationToken = default);

    Task<SamplingPlanDto> SetSamplingPlanActiveAsync(Guid samplingPlanId, bool active, CancellationToken cancellationToken = default);

    /// <summary>Sample size and acceptance number the plan gives for a lot quantity.</summary>
    Task<SampleSpecificationDto> PreviewSampleAsync(Guid samplingPlanId, decimal lotQuantity, CancellationToken cancellationToken = default);
}

/// <summary>The defect catalog and the sampling plans.</summary>
internal sealed class QualitySetupService(
    QualityData data,
    IAccessGuard guard,
    IAuditTrail audit) : IQualitySetupService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<IReadOnlyList<DefectCodeDto>> DefectCodesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var defectCodes = Db.DefectCodes.AsNoTracking();
        if (!includeInactive)
        {
            defectCodes = defectCodes.Where(defectCode => defectCode.IsActive);
        }
        var list = await defectCodes.OrderBy(defectCode => defectCode.Code).ToListAsync(cancellationToken);
        return list.Select(ToDto).ToList();
    }

    public async Task<DefectCodeDto> CreateDefectCodeAsync(
        DefectCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var defectCode = new DefectCode(
            request.Code,
            request.Name,
            request.Category,
            request.DefaultSeverity,
            request.Description);
        var codeExists = await Db.DefectCodes.AnyAsync(existing => existing.Code == defectCode.Code, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Defect code {defectCode.Code} already exists.");
        }
        Db.DefectCodes.Add(defectCode);
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(defectCode);
    }

    public async Task<DefectCodeDto> UpdateDefectCodeAsync(
        Guid defectCodeId,
        DefectCodeRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var defectCode = await Db.DefectCodes.FirstOrDefaultAsync(existing => existing.Id == defectCodeId, cancellationToken)
            ?? throw new NotFoundException("Defect code", defectCodeId);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(defectCode, expectedVersion);
        }
        defectCode.Update(request.Name, request.Category, request.DefaultSeverity, request.Description);
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(defectCode);
    }

    public async Task<DefectCodeDto> SetDefectCodeActiveAsync(
        Guid defectCodeId,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var defectCode = await Db.DefectCodes.FirstOrDefaultAsync(existing => existing.Id == defectCodeId, cancellationToken)
            ?? throw new NotFoundException("Defect code", defectCodeId);
        defectCode.SetActive(active);
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(defectCode);
    }

    public async Task<IReadOnlyList<SamplingPlanDto>> SamplingPlansAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var samplingPlans = Db.SamplingPlans.AsNoTracking().Include(samplingPlan => samplingPlan.Rows).AsQueryable();
        if (!includeInactive)
        {
            samplingPlans = samplingPlans.Where(samplingPlan => samplingPlan.IsActive);
        }
        var list = await samplingPlans.OrderBy(samplingPlan => samplingPlan.Code).ToListAsync(cancellationToken);
        return list.Select(ToDto).ToList();
    }

    public async Task<SamplingPlanDto> CreateSamplingPlanAsync(
        SamplingPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var samplingPlan = new SamplingPlan(
            request.Code,
            request.Name,
            request.Method,
            request.FixedSampleSize,
            request.SamplePercent,
            request.AcceptanceNumber,
            request.Description);
        var codeExists = await Db.SamplingPlans.AnyAsync(existing => existing.Code == samplingPlan.Code, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Sampling plan {samplingPlan.Code} already exists.");
        }
        ApplyRows(samplingPlan, request);
        Db.SamplingPlans.Add(samplingPlan);
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(samplingPlan);
    }

    public async Task<SamplingPlanDto> UpdateSamplingPlanAsync(
        Guid samplingPlanId,
        SamplingPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var samplingPlan = await LoadSamplingPlanAsync(samplingPlanId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            Db.ExpectVersion(samplingPlan, expectedVersion);
        }
        samplingPlan.Update(
            request.Name,
            request.Method,
            request.FixedSampleSize,
            request.SamplePercent,
            request.AcceptanceNumber,
            request.Description);
        ApplyRows(samplingPlan, request);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(SamplingPlan),
            samplingPlan.Id.ToString(),
            $"Sampling plan {samplingPlan.Code} changed ({samplingPlan.Method}). Open inspection lots keep the sample they were created with.");
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(samplingPlan);
    }

    public async Task<SamplingPlanDto> SetSamplingPlanActiveAsync(
        Guid samplingPlanId,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Plan, cancellationToken);
        var samplingPlan = await LoadSamplingPlanAsync(samplingPlanId, cancellationToken);
        samplingPlan.SetActive(active);
        await Db.SaveChangesAsync(cancellationToken);
        return ToDto(samplingPlan);
    }

    public async Task<SampleSpecificationDto> PreviewSampleAsync(
        Guid samplingPlanId,
        decimal lotQuantity,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Quality.Read, cancellationToken);
        var samplingPlan = await Db.SamplingPlans
            .AsNoTracking()
            .Include(existing => existing.Rows)
            .FirstOrDefaultAsync(existing => existing.Id == samplingPlanId, cancellationToken)
            ?? throw new NotFoundException("Sampling plan", samplingPlanId);
        var sample = samplingPlan.Determine(lotQuantity);
        return new SampleSpecificationDto(
            SamplingPlan.LotSizeOf(lotQuantity),
            sample.SampleSize,
            sample.AcceptanceNumber,
            sample.RejectionNumber);
    }

    private async Task<SamplingPlan> LoadSamplingPlanAsync(Guid samplingPlanId, CancellationToken cancellationToken)
    {
        return await Db.SamplingPlans
            .Include(existing => existing.Rows)
            .FirstOrDefaultAsync(existing => existing.Id == samplingPlanId, cancellationToken)
            ?? throw new NotFoundException("Sampling plan", samplingPlanId);
    }

    private static void ApplyRows(SamplingPlan samplingPlan, SamplingPlanRequest request)
    {
        if (samplingPlan.Method != SamplingMethod.LotSizeTable)
        {
            return;
        }
        var rows = request.Rows ?? [];
        if (rows.Count == 0)
        {
            throw new ValidationFailedException("rows", "A lot-size table needs at least one row.");
        }
        var rowData = rows
            .Select(row => new SamplingPlanRowData(row.FromLotSize, row.ToLotSize, row.SampleSize, row.AcceptanceNumber))
            .ToList();
        samplingPlan.ReplaceRows(rowData);
    }

    private static DefectCodeDto ToDto(DefectCode defectCode)
    {
        return new DefectCodeDto(
            defectCode.Id,
            defectCode.Code,
            defectCode.Name,
            defectCode.Category,
            defectCode.DefaultSeverity,
            defectCode.Description,
            defectCode.IsActive,
            defectCode.Version);
    }

    internal static SamplingPlanDto ToDto(SamplingPlan samplingPlan)
    {
        var rows = samplingPlan.Rows
            .OrderBy(row => row.FromLotSize)
            .Select(row => new SamplingPlanRowDto(row.FromLotSize, row.ToLotSize, row.SampleSize, row.AcceptanceNumber))
            .ToList();
        return new SamplingPlanDto(
            samplingPlan.Id,
            samplingPlan.Code,
            samplingPlan.Name,
            samplingPlan.Method,
            samplingPlan.FixedSampleSize,
            samplingPlan.SamplePercent,
            samplingPlan.AcceptanceNumber,
            samplingPlan.Description,
            samplingPlan.IsActive,
            rows,
            samplingPlan.Version);
    }
}
