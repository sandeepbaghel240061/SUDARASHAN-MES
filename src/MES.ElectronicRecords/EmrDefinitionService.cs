using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ElectronicRecords;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.ElectronicRecords;

public interface IEmrDefinitionService
{
    Task<IReadOnlyList<SignatureDefinitionDto>> ListSignatureDefinitionsAsync(CancellationToken cancellationToken = default);
    Task<SignatureDefinitionDto> CreateSignatureDefinitionAsync(SignatureDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<SignatureDefinitionDto> UpdateSignatureDefinitionAsync(Guid signatureDefinitionId, SignatureDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<SignatureDefinitionDto> AddSignatureStepAsync(Guid signatureDefinitionId, SignatureStepRequest request, CancellationToken cancellationToken = default);
    Task<SignatureDefinitionDto> RemoveSignatureStepAsync(Guid signatureDefinitionId, Guid stepId, CancellationToken cancellationToken = default);

    Task<PagedResult<EmrDefinitionSummaryDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> GetAsync(Guid definitionId, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> CreateAsync(EmrDefinitionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the header of a definition (the code stays). Refused once a report exists.</summary>
    Task<EmrDefinitionDto> UpdateAsync(Guid definitionId, EmrDefinitionRequest request, CancellationToken cancellationToken = default);

    /// <summary>A retired definition cannot be used for new reports; existing reports are not touched.</summary>
    Task<EmrDefinitionDto> SetActiveAsync(Guid definitionId, bool isActive, CancellationToken cancellationToken = default);

    Task<EmrDefinitionDto> AddRecordAsync(Guid definitionId, EmrRecordDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> UpdateRecordAsync(Guid definitionId, Guid recordDefinitionId, EmrRecordDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> RemoveRecordAsync(Guid definitionId, Guid recordDefinitionId, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> AddFieldAsync(Guid definitionId, Guid recordDefinitionId, EmrFieldDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> UpdateFieldAsync(Guid definitionId, Guid recordDefinitionId, Guid fieldId, EmrFieldDefinitionRequest request, CancellationToken cancellationToken = default);
    Task<EmrDefinitionDto> RemoveFieldAsync(Guid definitionId, Guid recordDefinitionId, Guid fieldId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Designs electronic manufacturing records. Because a report must always be read against the design it was made
/// with, the records and fields of a definition cannot change after the first report exists; a new version is
/// made under a new code and the old one is retired.
/// </summary>
internal sealed class EmrDefinitionService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit) : IEmrDefinitionService
{
    // ---- signature definitions ------------------------------------------------------------------

    public async Task<IReadOnlyList<SignatureDefinitionDto>> ListSignatureDefinitionsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var definitions = await db.EmrSignatureDefinitions
            .AsNoTracking()
            .Include(definition => definition.Steps)
            .OrderBy(definition => EF.Property<string>(definition, "Code"))
            .ToListAsync(cancellationToken);
        return definitions.Select(ToDto).ToList();
    }

    public async Task<SignatureDefinitionDto> CreateSignatureDefinitionAsync(
        SignatureDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = new EmrSignatureDefinition(request.Code, request.Description, request.EnforceSequence);
        var codeInUse = await db.EmrSignatureDefinitions.AnyAsync(existing => existing.Code == definition.Code, cancellationToken);
        if (codeInUse)
        {
            throw new ConflictException($"A signature definition with code {definition.Code} already exists.");
        }
        db.EmrSignatureDefinitions.Add(definition);
        audit.Record(AuditAction.Created, nameof(EmrSignatureDefinition), definition.Id.ToString(), $"Created signature definition {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<SignatureDefinitionDto> UpdateSignatureDefinitionAsync(
        Guid signatureDefinitionId,
        SignatureDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadSignatureDefinitionAsync(signatureDefinitionId, cancellationToken);
        definition.Update(request.Description, request.EnforceSequence);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<SignatureDefinitionDto> AddSignatureStepAsync(
        Guid signatureDefinitionId,
        SignatureStepRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadSignatureDefinitionAsync(signatureDefinitionId, cancellationToken);
        definition.AddStep(
            request.Code,
            request.SignatureClass,
            request.RoleName,
            request.SequenceNumber,
            request.Timeline,
            request.IsBlocking,
            request.Description);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    public async Task<SignatureDefinitionDto> RemoveSignatureStepAsync(
        Guid signatureDefinitionId,
        Guid stepId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadSignatureDefinitionAsync(signatureDefinitionId, cancellationToken);
        definition.RemoveStep(stepId);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(definition);
    }

    // ---- record definitions ---------------------------------------------------------------------

    public async Task<PagedResult<EmrDefinitionSummaryDto>> ListAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var definitions = db.EmrDefinitions.AsNoTracking().AsQueryable();
        if (!page.IncludeInactive)
        {
            definitions = definitions.Where(definition => definition.IsActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            definitions = definitions.Where(definition => EF.Functions.Like(definition.Code, pattern, "\\")
                || EF.Functions.Like(definition.Name.ToUpper(), pattern, "\\"));
        }
        var totalCount = await definitions.CountAsync(cancellationToken);
        var pageOfDefinitions = await definitions
            .OrderBy(definition => definition.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(definition => new
            {
                definition.Id,
                definition.Code,
                definition.Name,
                definition.IsActive,
                RecordCount = definition.Records.Count,
            })
            .ToListAsync(cancellationToken);
        var definitionIds = pageOfDefinitions.Select(definition => definition.Id).ToList();
        var reportCounts = await db.EmrHeaders
            .Where(header => definitionIds.Contains(header.EmrDefinitionId))
            .GroupBy(header => header.EmrDefinitionId)
            .Select(group => new { DefinitionId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.DefinitionId, group => group.Count, cancellationToken);
        var summaries = pageOfDefinitions
            .Select(definition => new EmrDefinitionSummaryDto(
                definition.Id,
                definition.Code,
                definition.Name,
                definition.IsActive,
                definition.RecordCount,
                reportCounts.GetValueOrDefault(definition.Id)))
            .ToList();
        return new PagedResult<EmrDefinitionSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<EmrDefinitionDto> GetAsync(Guid definitionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var definition = await LoadDefinitionAsync(definitionId, track: false, cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> CreateAsync(EmrDefinitionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = new EmrDefinition(
            request.Code,
            request.Name,
            request.Description,
            request.KeyNames,
            request.Reference,
            request.RetentionDays);
        var codeInUse = await db.EmrDefinitions.AnyAsync(existing => existing.Code == definition.Code, cancellationToken);
        if (codeInUse)
        {
            throw new ConflictException($"An electronic record definition with code {definition.Code} already exists.");
        }
        db.EmrDefinitions.Add(definition);
        audit.Record(AuditAction.Created, nameof(EmrDefinition), definition.Id.ToString(), $"Created electronic record definition {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> UpdateAsync(Guid definitionId, EmrDefinitionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadDefinitionAsync(definitionId, track: true, cancellationToken);
        await EnsureNoReportsAsync(definition, cancellationToken);
        definition.Update(request.Name, request.Description, request.KeyNames, request.Reference, request.RetentionDays);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> SetActiveAsync(Guid definitionId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadDefinitionAsync(definitionId, track: true, cancellationToken);
        definition.SetActive(isActive);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(EmrDefinition),
            definition.Id.ToString(),
            $"{(isActive ? "Activated" : "Retired")} electronic record definition {definition.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> AddRecordAsync(Guid definitionId, EmrRecordDefinitionRequest request, CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        await EnsureSignatureDefinitionExistsAsync(request.SignatureDefinitionId, cancellationToken);
        definition.AddRecord(
            request.Name,
            request.Description,
            request.BreakdownCode,
            request.ExceptionOnly,
            request.SignatureDefinitionId);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> UpdateRecordAsync(
        Guid definitionId,
        Guid recordDefinitionId,
        EmrRecordDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        await EnsureSignatureDefinitionExistsAsync(request.SignatureDefinitionId, cancellationToken);
        definition.UpdateRecord(recordDefinitionId, request.Description, request.BreakdownCode, request.ExceptionOnly, request.SignatureDefinitionId);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> RemoveRecordAsync(Guid definitionId, Guid recordDefinitionId, CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        definition.RemoveRecord(recordDefinitionId);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> AddFieldAsync(
        Guid definitionId,
        Guid recordDefinitionId,
        EmrFieldDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        definition.RecordDefinition(recordDefinitionId)
            .AddField(request.Name, request.Description, request.FieldType, request.AllowNull, request.AllowEdit);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> UpdateFieldAsync(
        Guid definitionId,
        Guid recordDefinitionId,
        Guid fieldId,
        EmrFieldDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        definition.RecordDefinition(recordDefinitionId)
            .UpdateField(fieldId, request.Description, request.FieldType, request.AllowNull, request.AllowEdit);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    public async Task<EmrDefinitionDto> RemoveFieldAsync(
        Guid definitionId,
        Guid recordDefinitionId,
        Guid fieldId,
        CancellationToken cancellationToken = default)
    {
        var definition = await LoadForDesignAsync(definitionId, cancellationToken);
        definition.RecordDefinition(recordDefinitionId).RemoveField(fieldId);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(definition, cancellationToken);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<EmrDefinition> LoadForDesignAsync(Guid definitionId, CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Design, cancellationToken);
        var definition = await LoadDefinitionAsync(definitionId, track: true, cancellationToken);
        await EnsureNoReportsAsync(definition, cancellationToken);
        return definition;
    }

    private async Task<EmrDefinition> LoadDefinitionAsync(Guid definitionId, bool track, CancellationToken cancellationToken)
    {
        var definitions = db.EmrDefinitions
            .Include(definition => definition.Records)
            .ThenInclude(record => record.Fields)
            .AsQueryable();
        if (!track)
        {
            definitions = definitions.AsNoTracking();
        }
        return await definitions.FirstOrDefaultAsync(definition => definition.Id == definitionId, cancellationToken)
            ?? throw new NotFoundException("Electronic record definition", definitionId);
    }

    private async Task<EmrSignatureDefinition> LoadSignatureDefinitionAsync(Guid signatureDefinitionId, CancellationToken cancellationToken)
    {
        return await db.EmrSignatureDefinitions
            .Include(definition => definition.Steps)
            .FirstOrDefaultAsync(definition => definition.Id == signatureDefinitionId, cancellationToken)
            ?? throw new NotFoundException("Signature definition", signatureDefinitionId);
    }

    private async Task EnsureNoReportsAsync(EmrDefinition definition, CancellationToken cancellationToken)
    {
        var hasReports = await db.EmrHeaders.AnyAsync(header => header.EmrDefinitionId == definition.Id, cancellationToken);
        if (hasReports)
        {
            throw new ConflictException(
                $"Reports already exist for {definition.Code}, so its design is fixed. Make a new definition with a new code and retire this one.");
        }
    }

    private async Task EnsureSignatureDefinitionExistsAsync(Guid? signatureDefinitionId, CancellationToken cancellationToken)
    {
        if (signatureDefinitionId is { } id
            && !await db.EmrSignatureDefinitions.AnyAsync(existing => existing.Id == id, cancellationToken))
        {
            throw new ValidationFailedException("signatureDefinitionId", "Signature definition not found.");
        }
    }

    private async Task<EmrDefinitionDto> ToDtoAsync(EmrDefinition definition, CancellationToken cancellationToken)
    {
        var reportCount = await db.EmrHeaders.CountAsync(header => header.EmrDefinitionId == definition.Id, cancellationToken);
        var signatureDefinitionIds = definition.Records
            .Where(record => record.SignatureDefinitionId != null)
            .Select(record => record.SignatureDefinitionId!.Value)
            .Distinct()
            .ToList();
        var signatureCodes = await db.EmrSignatureDefinitions
            .AsNoTracking()
            .Where(signatureDefinition => signatureDefinitionIds.Contains(signatureDefinition.Id))
            .ToDictionaryAsync(signatureDefinition => signatureDefinition.Id, signatureDefinition => signatureDefinition.Code, cancellationToken);
        var records = definition.Records
            .OrderBy(record => record.BreakdownCode, BreakdownCodeComparer.Instance)
            .Select(record => new EmrRecordDefinitionDto(
                record.Id,
                record.Name,
                record.Description,
                record.BreakdownCode,
                record.ExceptionOnly,
                record.SignatureDefinitionId,
                record.SignatureDefinitionId is { } signatureId ? signatureCodes.GetValueOrDefault(signatureId) : null,
                record.Fields
                    .OrderBy(field => field.Name, StringComparer.Ordinal)
                    .Select(field => new EmrFieldDefinitionDto(
                        field.Id,
                        field.Name,
                        field.Description,
                        field.FieldType,
                        field.AllowNull,
                        field.AllowEdit))
                    .ToList()))
            .ToList();
        return new EmrDefinitionDto(
            definition.Id,
            definition.Code,
            definition.Name,
            definition.Description,
            definition.KeyNameList,
            definition.Reference,
            definition.RetentionDays,
            definition.IsActive,
            reportCount,
            records,
            definition.Version);
    }

    private static SignatureDefinitionDto ToDto(EmrSignatureDefinition definition)
    {
        var steps = definition.Steps
            .OrderBy(step => step.SequenceNumber)
            .ThenBy(step => step.Code, StringComparer.Ordinal)
            .Select(step => new SignatureStepDto(
                step.Id,
                step.Code,
                step.SignatureClass,
                step.RoleName,
                step.SequenceNumber,
                step.Timeline,
                step.IsBlocking,
                step.Description))
            .ToList();
        return new SignatureDefinitionDto(definition.Id, definition.Code, definition.Description, definition.EnforceSequence, steps, definition.Version);
    }
}

/// <summary>Sorts breakdown structure codes by their numbers, so 1.2 comes before 1.10.</summary>
internal sealed class BreakdownCodeComparer : IComparer<string>
{
    public static readonly BreakdownCodeComparer Instance = new();

    public int Compare(string? left, string? right)
    {
        var leftParts = (left ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries);
        var rightParts = (right ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < Math.Min(leftParts.Length, rightParts.Length); index++)
        {
            var leftNumber = int.TryParse(leftParts[index], out var parsedLeft) ? parsedLeft : 0;
            var rightNumber = int.TryParse(rightParts[index], out var parsedRight) ? parsedRight : 0;
            if (leftNumber != rightNumber)
            {
                return leftNumber.CompareTo(rightNumber);
            }
        }
        return leftParts.Length.CompareTo(rightParts.Length);
    }
}
