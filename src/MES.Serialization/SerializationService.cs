using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Serialization;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Serialization;

public interface ISerializationService
{
    Task<IReadOnlyList<SerialSchemeDto>> ListSchemesAsync(CancellationToken cancellationToken = default);
    Task<SerialSchemeDto> GetSchemeAsync(Guid materialId, CancellationToken cancellationToken = default);
    Task<SerialSchemeDto> SaveSchemeAsync(Guid materialId, SaveSerialSchemeRequest request, CancellationToken cancellationToken = default);
    Task<SerialPreviewDto> PreviewAsync(Guid materialId, int count, CancellationToken cancellationToken = default);
    Task<SerialPreviewDto> ReserveAsync(Guid materialId, ReserveSerialNumbersRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DefectGranularityRuleDto>> ListGranularityRulesAsync(CancellationToken cancellationToken = default);
    Task<DefectGranularityRuleDto> SaveGranularityRuleAsync(SaveDefectGranularityRequest request, CancellationToken cancellationToken = default);
    Task DeleteGranularityRuleAsync(Guid ruleId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Serial number schemes per material (generation pattern, reset policy, unique numbers) and the rules that say at
/// which level defects are logged. Also the allocator the warehouse module uses when output of a serial-controlled
/// material is received.
/// </summary>
internal sealed class SerializationService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : ISerializationService, ISerialNumberAllocator, IDefectGranularityResolver
{
    public async Task<IReadOnlyList<SerialSchemeDto>> ListSchemesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Read, cancellationToken);
        var schemes = await db.SerialNumberSchemes.AsNoTracking().OrderBy(scheme => scheme.CreatedAtUtc).ToListAsync(cancellationToken);
        var materialIds = schemes.Select(scheme => scheme.MaterialId).ToList();
        var materials = await db.Materials.AsNoTracking().Where(material => materialIds.Contains(material.Id)).ToDictionaryAsync(material => material.Id, cancellationToken);
        return schemes.Where(scheme => materials.ContainsKey(scheme.MaterialId)).Select(scheme => ToDto(scheme, materials[scheme.MaterialId])).ToList();
    }

    public async Task<SerialSchemeDto> GetSchemeAsync(Guid materialId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Read, cancellationToken);
        var material = await LoadMaterialAsync(materialId, cancellationToken);
        var scheme = await db.SerialNumberSchemes.AsNoTracking().FirstOrDefaultAsync(existing => existing.MaterialId == materialId, cancellationToken)
            ?? throw new NotFoundException("Serial number scheme", materialId);
        return ToDto(scheme, material);
    }

    public async Task<SerialSchemeDto> SaveSchemeAsync(Guid materialId, SaveSerialSchemeRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Manage, cancellationToken);
        var material = await LoadMaterialAsync(materialId, cancellationToken);
        if (!material.IsSerialControlled)
        {
            throw new ValidationFailedException("materialId", $"Material {material.Code} is not serial-controlled. Mark it as serial-controlled in the master data first.");
        }
        var scheme = await db.SerialNumberSchemes.FirstOrDefaultAsync(existing => existing.MaterialId == materialId, cancellationToken);
        if (scheme is null)
        {
            scheme = new SerialNumberScheme(materialId, request.Pattern, request.SequenceLength, request.StartAt, request.ResetPolicy);
            db.SerialNumberSchemes.Add(scheme);
        }
        else
        {
            scheme.Configure(request.Pattern, request.SequenceLength, request.StartAt, request.ResetPolicy);
        }
        scheme.Activate(request.IsActive);
        audit.Record(AuditAction.BusinessEvent, nameof(SerialNumberScheme), scheme.Id.ToString(), $"Serial number scheme of {material.Code} set to {scheme.Pattern}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(scheme, material);
    }

    public async Task<SerialPreviewDto> PreviewAsync(Guid materialId, int count, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Read, cancellationToken);
        var material = await LoadMaterialAsync(materialId, cancellationToken);
        var scheme = await db.SerialNumberSchemes.AsNoTracking().FirstOrDefaultAsync(existing => existing.MaterialId == materialId, cancellationToken)
            ?? throw new NotFoundException("Serial number scheme", materialId);
        var now = clock.UtcNow;
        var first = scheme.PeriodKey == scheme.PeriodOf(now) ? scheme.NextSequence : scheme.StartAt;
        var context = new SerialNumberContext(now, "ORDER-NUMBER", "LINE", "PLANT", material.Code);
        var numbers = Enumerable.Range(0, Math.Clamp(count, 1, 20)).Select(offset => scheme.Format(first + offset, context)).ToList();
        return new SerialPreviewDto(numbers);
    }

    public async Task<SerialPreviewDto> ReserveAsync(Guid materialId, ReserveSerialNumbersRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Manage, cancellationToken);
        var material = await LoadMaterialAsync(materialId, cancellationToken);
        var allocated = await AllocateAsync(
            new SerialAllocationRequest(materialId, material.Code, request.Count, null, request.OrderNumber, request.LineCode, request.PlantCode),
            cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(SerialNumberScheme), materialId.ToString(), $"{allocated.Count} serial numbers reserved for {material.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return new SerialPreviewDto(allocated);
    }

    /// <summary>Hands out numbers and advances the counter in the current unit of work (the caller saves).</summary>
    public async Task<IReadOnlyList<string>> AllocateAsync(SerialAllocationRequest request, CancellationToken cancellationToken = default)
    {
        var scheme = await db.SerialNumberSchemes.FirstOrDefaultAsync(existing => existing.MaterialId == request.MaterialId && existing.IsActive, cancellationToken);
        if (scheme is null)
        {
            // No scheme for this material: the default ORDER-0001 numbering.
            var fallback = new OrderPrefixSerialNumberAllocator(db);
            return await fallback.AllocateAsync(request, cancellationToken);
        }
        var now = clock.UtcNow;
        var context = new SerialNumberContext(now, request.OrderNumber, request.LineCode, request.PlantCode, request.MaterialCode);
        var allocated = new List<string>();
        var guardCounter = 0;
        while (allocated.Count < request.Count)
        {
            var needed = request.Count - allocated.Count;
            var first = scheme.Reserve(needed, now);
            var candidates = Enumerable.Range(0, needed).Select(offset => scheme.Format(first + offset, context)).ToList();
            var alreadyUsed = await db.SerialUnits.AsNoTracking()
                .Where(serialUnit => serialUnit.MaterialId == request.MaterialId && candidates.Contains(serialUnit.SerialNumber))
                .Select(serialUnit => serialUnit.SerialNumber)
                .ToListAsync(cancellationToken);
            allocated.AddRange(candidates.Where(candidate => !alreadyUsed.Contains(candidate)));
            if (++guardCounter > 20)
            {
                throw new ConflictException($"No free serial numbers could be found for {request.MaterialCode}; check the scheme.");
            }
        }
        return allocated;
    }

    // ---- defect granularity ----------------------------------------------------------------------

    public async Task<IReadOnlyList<DefectGranularityRuleDto>> ListGranularityRulesAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Read, cancellationToken);
        var rules = await db.DefectGranularityRules.AsNoTracking().OrderBy(rule => rule.Scope).ToListAsync(cancellationToken);
        var result = new List<DefectGranularityRuleDto>();
        foreach (var rule in rules)
        {
            result.Add(new DefectGranularityRuleDto(rule.Id, rule.Scope, rule.ScopeId, await ScopeCodeAsync(rule.Scope, rule.ScopeId, cancellationToken), rule.Granularity));
        }
        return result;
    }

    public async Task<DefectGranularityRuleDto> SaveGranularityRuleAsync(SaveDefectGranularityRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Manage, cancellationToken);
        var scopeCode = await ScopeCodeAsync(request.Scope, request.ScopeId, cancellationToken);
        if (scopeCode.Length == 0)
        {
            throw new ValidationFailedException("scopeId", "The plant, line or product does not exist.");
        }
        var rule = await db.DefectGranularityRules.FirstOrDefaultAsync(existing => existing.Scope == request.Scope && existing.ScopeId == request.ScopeId, cancellationToken);
        if (rule is null)
        {
            rule = new DefectGranularityRule(request.Scope, request.ScopeId, request.Granularity);
            db.DefectGranularityRules.Add(rule);
        }
        else
        {
            rule.Set(request.Granularity);
        }
        audit.Record(AuditAction.BusinessEvent, nameof(DefectGranularityRule), rule.Id.ToString(), $"Defects of {request.Scope} {scopeCode} are logged per {request.Granularity}");
        await db.SaveChangesAsync(cancellationToken);
        return new DefectGranularityRuleDto(rule.Id, rule.Scope, rule.ScopeId, scopeCode, rule.Granularity);
    }

    public async Task DeleteGranularityRuleAsync(Guid ruleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Serialization.Manage, cancellationToken);
        var rule = await db.DefectGranularityRules.FirstOrDefaultAsync(existing => existing.Id == ruleId, cancellationToken)
            ?? throw new NotFoundException("Defect granularity rule", ruleId);
        db.DefectGranularityRules.Remove(rule);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The most specific rule wins: product, then production line, then plant.</summary>
    public async Task<DefectGranularity> ResolveAsync(Guid? productId, Guid? productionLineId, Guid? plantId, CancellationToken cancellationToken = default)
    {
        var rules = await db.DefectGranularityRules.AsNoTracking().ToListAsync(cancellationToken);
        DefectGranularity? Find(DefectGranularityScope scope, Guid? scopeId) =>
            scopeId is null ? null : rules.FirstOrDefault(rule => rule.Scope == scope && rule.ScopeId == scopeId)?.Granularity;
        return Find(DefectGranularityScope.Product, productId)
            ?? Find(DefectGranularityScope.ProductionLine, productionLineId)
            ?? Find(DefectGranularityScope.Plant, plantId)
            ?? DefectGranularity.Unspecified;
    }

    private async Task<string> ScopeCodeAsync(DefectGranularityScope scope, Guid scopeId, CancellationToken cancellationToken)
    {
        var code = scope switch
        {
            DefectGranularityScope.Plant => await db.Plants.AsNoTracking().Where(plant => plant.Id == scopeId).Select(plant => plant.Code).FirstOrDefaultAsync(cancellationToken),
            DefectGranularityScope.ProductionLine => await db.ProductionLines.AsNoTracking().Where(line => line.Id == scopeId).Select(line => line.Code).FirstOrDefaultAsync(cancellationToken),
            _ => await db.Products.AsNoTracking().Where(product => product.Id == scopeId).Select(product => product.Code).FirstOrDefaultAsync(cancellationToken),
        };
        return code ?? string.Empty;
    }

    private async Task<MES.Domain.MasterData.Material> LoadMaterialAsync(Guid materialId, CancellationToken cancellationToken)
    {
        return await db.Materials.AsNoTracking().FirstOrDefaultAsync(material => material.Id == materialId, cancellationToken)
            ?? throw new NotFoundException("Material", materialId);
    }

    private SerialSchemeDto ToDto(SerialNumberScheme scheme, MES.Domain.MasterData.Material material)
    {
        var now = clock.UtcNow;
        var next = scheme.PeriodKey == scheme.PeriodOf(now) ? scheme.NextSequence : scheme.StartAt;
        var example = scheme.Format(next, new SerialNumberContext(now, "ORDER-NUMBER", "LINE", "PLANT", material.Code));
        return new SerialSchemeDto(
            scheme.Id, scheme.MaterialId, material.Code, material.Name, material.IsSerialControlled, scheme.Pattern,
            scheme.SequenceLength, scheme.StartAt, scheme.ResetPolicy, scheme.NextSequence, scheme.PeriodKey, scheme.IsActive, example);
    }
}
