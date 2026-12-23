using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ModelDefects;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.ModelDefects;

public interface IModelComponentMappingService
{
    /// <summary>The parts of the model, their mappings and the parts that have none.</summary>
    Task<ComponentMappingOverviewDto> GetOverviewAsync(Guid model3DId, CancellationToken cancellationToken = default);

    /// <summary>Proposals for the unmapped parts, found by comparing part names with materials, tools and machines.</summary>
    Task<IReadOnlyList<ComponentSuggestionDto>> SuggestAsync(Guid model3DId, double? minimumScore, CancellationToken cancellationToken = default);

    Task<ComponentMappingDto> AddAsync(Guid model3DId, ComponentMappingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Saves the proposals a person accepted. Proposals that are no longer valid are skipped and reported.</summary>
    Task<IReadOnlyList<ComponentMappingDto>> AcceptSuggestionsAsync(Guid model3DId, AcceptSuggestionsRequest request, CancellationToken cancellationToken = default);

    Task RemoveAsync(Guid model3DId, Guid mappingId, CancellationToken cancellationToken = default);
}

internal sealed class ModelComponentMappingService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit) : IModelComponentMappingService
{
    public async Task<ComponentMappingOverviewDto> GetOverviewAsync(Guid model3DId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Read, cancellationToken);
        var model = await LoadModelAsync(model3DId, cancellationToken);
        var mappings = await db.ModelComponentMappings
            .AsNoTracking()
            .Where(mapping => mapping.Model3DId == model3DId)
            .OrderBy(mapping => mapping.PartName).ThenBy(mapping => mapping.TargetKind)
            .ToListAsync(cancellationToken);
        var mappedPartNames = mappings.Select(mapping => mapping.PartName).ToHashSet();
        var unmappedParts = model.PartNameList.Where(partName => !mappedPartNames.Contains(partName)).ToList();
        return new ComponentMappingOverviewDto(
            model.Id,
            model.Code,
            model.PartNameList,
            mappings.Select(ToDto).ToList(),
            unmappedParts);
    }

    public async Task<IReadOnlyList<ComponentSuggestionDto>> SuggestAsync(
        Guid model3DId,
        double? minimumScore,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Map, cancellationToken);
        var model = await LoadModelAsync(model3DId, cancellationToken);
        var mappedPartNames = await db.ModelComponentMappings
            .AsNoTracking()
            .Where(mapping => mapping.Model3DId == model3DId)
            .Select(mapping => mapping.PartName)
            .ToListAsync(cancellationToken);
        var unmappedParts = model.PartNameList.Where(partName => !mappedPartNames.Contains(partName)).ToList();
        if (unmappedParts.Count == 0)
        {
            return [];
        }

        var candidates = new List<MappingCandidate>();
        var materials = await db.Materials.AsNoTracking().Select(material => new { material.Code, material.Name }).ToListAsync(cancellationToken);
        candidates.AddRange(materials.Select(material => new MappingCandidate(ComponentTargetKind.BomComponent, material.Code, material.Name)));
        var tools = await db.Tools.AsNoTracking().Select(tool => new { tool.Code, tool.Name }).ToListAsync(cancellationToken);
        candidates.AddRange(tools.Select(tool => new MappingCandidate(ComponentTargetKind.Tool, tool.Code, tool.Name)));
        var machines = await db.Machines.AsNoTracking().Select(machine => new { machine.Code, machine.Name }).ToListAsync(cancellationToken);
        candidates.AddRange(machines.Select(machine => new MappingCandidate(ComponentTargetKind.MachinePart, machine.Code, machine.Name)));

        var suggestions = new List<ComponentSuggestionDto>();
        foreach (var partName in unmappedParts)
        {
            suggestions.AddRange(ComponentNameMatcher.Suggest(
                partName,
                candidates,
                minimumScore ?? ComponentNameMatcher.DefaultMinimumScore));
        }
        return suggestions;
    }

    public async Task<ComponentMappingDto> AddAsync(Guid model3DId, ComponentMappingRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Map, cancellationToken);
        var model = await LoadModelAsync(model3DId, cancellationToken);
        var mapping = await CreateMappingAsync(model, request, ComponentMappingSource.Manual, cancellationToken);
        db.ModelComponentMappings.Add(mapping);
        audit.Record(
            AuditAction.Created,
            nameof(ModelComponentMapping),
            mapping.Id.ToString(),
            $"Part {mapping.PartName} of model {model.Code} mapped to {mapping.TargetKind} {mapping.TargetCode}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(mapping);
    }

    public async Task<IReadOnlyList<ComponentMappingDto>> AcceptSuggestionsAsync(
        Guid model3DId,
        AcceptSuggestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Map, cancellationToken);
        var model = await LoadModelAsync(model3DId, cancellationToken);
        var created = new List<ModelComponentMapping>();
        foreach (var suggestion in request.Suggestions)
        {
            var mapping = await CreateMappingAsync(model, suggestion, ComponentMappingSource.AcceptedSuggestion, cancellationToken);
            // A suggestion accepted twice in one request counts once.
            var duplicateInRequest = created.Any(existing => existing.PartName == mapping.PartName
                && existing.TargetKind == mapping.TargetKind);
            if (!duplicateInRequest)
            {
                created.Add(mapping);
            }
        }
        db.ModelComponentMappings.AddRange(created);
        audit.Record(
            AuditAction.Created,
            nameof(ModelComponentMapping),
            model.Id.ToString(),
            $"{created.Count} suggested mappings accepted for model {model.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return created.Select(ToDto).ToList();
    }

    public async Task RemoveAsync(Guid model3DId, Guid mappingId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ModelDefects.Map, cancellationToken);
        var mapping = await db.ModelComponentMappings
            .FirstOrDefaultAsync(existing => existing.Id == mappingId && existing.Model3DId == model3DId, cancellationToken)
            ?? throw new NotFoundException("Component mapping", mappingId);
        db.ModelComponentMappings.Remove(mapping);
        audit.Record(
            AuditAction.Deleted,
            nameof(ModelComponentMapping),
            mapping.Id.ToString(),
            $"Mapping of part {mapping.PartName} to {mapping.TargetKind} {mapping.TargetCode} removed");
        await db.SaveChangesAsync(cancellationToken);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<Domain.Models3D.Model3D> LoadModelAsync(Guid model3DId, CancellationToken cancellationToken)
    {
        return await db.Models3D.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == model3DId, cancellationToken)
            ?? throw new NotFoundException("3D model", model3DId);
    }

    /// <summary>Checks the part and the target and builds the mapping. Throws a readable error when something is wrong.</summary>
    private async Task<ModelComponentMapping> CreateMappingAsync(
        Domain.Models3D.Model3D model,
        ComponentMappingRequest request,
        ComponentMappingSource source,
        CancellationToken cancellationToken)
    {
        var partName = (request.PartName ?? string.Empty).Trim();
        if (!model.PartNameList.Contains(partName, StringComparer.Ordinal))
        {
            throw new ValidationFailedException("partName", $"The model {model.Code} has no part named '{partName}'.");
        }
        var targetCode = (request.TargetCode ?? string.Empty).Trim().ToUpperInvariant();
        var targetName = await ResolveTargetNameAsync(request.TargetKind, targetCode, cancellationToken);

        var alreadyMapped = await db.ModelComponentMappings.AnyAsync(
            existing => existing.Model3DId == model.Id
                && existing.PartName == partName
                && existing.TargetKind == request.TargetKind,
            cancellationToken);
        if (alreadyMapped)
        {
            throw new ConflictException($"The part '{partName}' is already mapped to a {request.TargetKind}. Remove that mapping first.");
        }
        return new ModelComponentMapping(model.Id, partName, request.TargetKind, targetCode, targetName, source, request.Notes);
    }

    /// <summary>Finds the target in the MES and returns its name; throws when it does not exist.</summary>
    private async Task<string> ResolveTargetNameAsync(ComponentTargetKind kind, string targetCode, CancellationToken cancellationToken)
    {
        string? name = kind switch
        {
            ComponentTargetKind.BomComponent => await db.Materials.AsNoTracking()
                .Where(material => material.Code == targetCode).Select(material => material.Name).FirstOrDefaultAsync(cancellationToken),
            ComponentTargetKind.Product => await db.Products.AsNoTracking()
                .Where(product => product.Code == targetCode).Select(product => product.Name).FirstOrDefaultAsync(cancellationToken),
            ComponentTargetKind.Tool => await db.Tools.AsNoTracking()
                .Where(tool => tool.Code == targetCode).Select(tool => tool.Name).FirstOrDefaultAsync(cancellationToken),
            ComponentTargetKind.MachinePart => await db.Machines.AsNoTracking()
                .Where(machine => machine.Code == targetCode).Select(machine => machine.Name).FirstOrDefaultAsync(cancellationToken),
            ComponentTargetKind.Operation => await ResolveOperationNameAsync(targetCode, cancellationToken),
            _ => null,
        };
        return name ?? throw new ValidationFailedException("targetCode", $"No {kind} with code {targetCode} exists.");
    }

    /// <summary>An operation code is the routing code, a slash and the operation number, for example RT-1/10.</summary>
    private async Task<string?> ResolveOperationNameAsync(string operationCode, CancellationToken cancellationToken)
    {
        var slashIndex = operationCode.LastIndexOf('/');
        if (slashIndex <= 0 || !int.TryParse(operationCode[(slashIndex + 1)..], out var operationNumber))
        {
            throw new ValidationFailedException("targetCode", "An operation code is the routing code, a slash and the operation number, for example RT-1/10.");
        }
        var routingCode = operationCode[..slashIndex];
        return await db.Routings.AsNoTracking()
            .Where(routing => routing.Code == routingCode)
            .SelectMany(routing => routing.Revisions)
            .SelectMany(revision => revision.Operations)
            .Where(operation => operation.OperationNumber == operationNumber)
            .Select(operation => operation.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static ComponentMappingDto ToDto(ModelComponentMapping mapping) => new(
        mapping.Id,
        mapping.PartName,
        mapping.TargetKind,
        mapping.TargetCode,
        mapping.TargetName,
        mapping.Source,
        mapping.Notes);
}
