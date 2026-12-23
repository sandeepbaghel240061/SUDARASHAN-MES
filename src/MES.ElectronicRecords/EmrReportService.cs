using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.ElectronicRecords;
using MES.Domain.Pharmaceutical;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ElectronicRecords;

public interface IEmrReportService
{
    Task<PagedResult<EmrReportSummaryDto>> ListAsync(PageRequest page, EmrReportFilter filter, CancellationToken cancellationToken = default);
    Task<EmrReportDto> GetAsync(Guid headerId, CancellationToken cancellationToken = default);

    /// <summary>Opens a report for a key (emr.record). Two reports cannot have the same key.</summary>
    Task<EmrReportDto> OpenAsync(OpenEmrReportRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a record in a report (emr.record). A record that is only kept for exceptions is skipped unless the
    /// request says it is an exception. The result tells whether production is blocked by an inline signature.
    /// </summary>
    Task<SaveEmrRecordResult> SaveRecordAsync(Guid headerId, SaveEmrRecordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Corrects a value that allows it, with a reason and the user's password (emr.manage).</summary>
    Task<EmrReportDto> CorrectValueAsync(Guid headerId, Guid recordId, CorrectEmrValueRequest request, CancellationToken cancellationToken = default);

    Task<EmrReportDto> AnnotateAsync(Guid headerId, EmrAnnotationRequest request, CancellationToken cancellationToken = default);
    Task<EmrReportDto> CancelRecordAsync(Guid headerId, Guid recordId, EmrReasonRequest request, CancellationToken cancellationToken = default);
    Task<EmrReportDto> ReactivateRecordAsync(Guid headerId, Guid recordId, EmrReasonRequest request, CancellationToken cancellationToken = default);
    Task<EmrReportDto> RequestSignatureAsync(Guid headerId, Guid recordId, RequestEmrSignatureRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives a signature (emr.sign). The password is checked again and the user needs the role of the signature.</summary>
    Task<EmrReportDto> SignAsync(Guid headerId, Guid recordId, Guid signatureId, SignEmrRequest request, CancellationToken cancellationToken = default);

    Task<EmrReportDto> CancelSignatureAsync(Guid headerId, Guid recordId, Guid signatureId, EmrReasonRequest request, CancellationToken cancellationToken = default);
    Task<EmrReportDto> ChangeStatusAsync(Guid headerId, ChangeEmrStatusRequest request, CancellationToken cancellationToken = default);

    /// <summary>Signatures that are waiting. With <paramref name="onlyMine"/> only those the signed-in user may give.</summary>
    Task<IReadOnlyList<EmrSignOffItemDto>> SignOffListAsync(bool onlyMine, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmrExceptionItemDto>> ExceptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Tells whether the production that depends on the report may continue (no inline signature open).</summary>
    Task<EmrProductionGateDto> ProductionGateAsync(Guid headerId, CancellationToken cancellationToken = default);

    /// <summary>Checks the signatures of every record against their hashes, the chain and the current content.</summary>
    Task<EmrIntegrityDto> VerifyAsync(Guid headerId, CancellationToken cancellationToken = default);

    Task<string> PreviewHtmlAsync(Guid headerId, CancellationToken cancellationToken = default);
}

internal sealed class EmrReportService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IUserDirectory userDirectory,
    IPasswordVerifier passwordVerifier,
    IClock clock) : IEmrReportService
{
    private const string NumberPrefix = "EMR";

    // ---- reading --------------------------------------------------------------------------------

    public async Task<PagedResult<EmrReportSummaryDto>> ListAsync(
        PageRequest page,
        EmrReportFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var headers = db.EmrHeaders.AsNoTracking().AsQueryable();
        if (filter.Status is { } status)
        {
            headers = headers.Where(header => header.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.DefinitionCode))
        {
            var definitionCode = filter.DefinitionCode.Trim().ToUpperInvariant();
            headers = headers.Where(header => header.DefinitionCode == definitionCode);
        }
        if (filter.ProductionOrderId is { } orderId)
        {
            headers = headers.Where(header => header.ProductionOrderId == orderId);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            headers = headers.Where(header => EF.Functions.Like(header.Number.ToUpper(), pattern, "\\")
                || EF.Functions.Like(header.KeyText.ToUpper(), pattern, "\\")
                || (header.OrderNumber != null && EF.Functions.Like(header.OrderNumber.ToUpper(), pattern, "\\")));
        }
        var totalCount = await headers.CountAsync(cancellationToken);
        var pageOfHeaders = await headers
            .OrderByDescending(header => header.Number)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(header => new
            {
                Header = header,
                RecordCount = header.Records.Count,
                OpenSignatureCount = header.Records
                    .Where(record => record.Status == EmrRecordStatus.Active)
                    .SelectMany(record => record.Signatures)
                    .Count(signature => signature.Status == EmrSignatureStatus.Pending),
            })
            .ToListAsync(cancellationToken);
        var summaries = pageOfHeaders
            .Select(row => Summary(row.Header, row.RecordCount, row.OpenSignatureCount))
            .ToList();
        return new PagedResult<EmrReportSummaryDto>(summaries, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<EmrReportDto> GetAsync(Guid headerId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var header = await LoadAsync(headerId, track: false, cancellationToken);
        return ToDto(header);
    }

    public async Task<string> PreviewHtmlAsync(Guid headerId, CancellationToken cancellationToken = default)
    {
        var report = await GetAsync(headerId, cancellationToken);
        return EmrReportRenderer.ToHtml(report);
    }

    public async Task<IReadOnlyList<EmrSignOffItemDto>> SignOffListAsync(bool onlyMine, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        HashSet<string>? myRoleNames = null;
        if (onlyMine)
        {
            myRoleNames = (await RoleNamesOfCurrentUserAsync(cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        var headers = await db.EmrHeaders
            .AsNoTracking()
            .Include(header => header.Records)
            .ThenInclude(record => record.Signatures)
            .Where(header => header.Status != EmrHeaderStatus.Cancelled
                && header.Records.Any(record => record.Status == EmrRecordStatus.Active
                    && record.Signatures.Any(signature => signature.Status == EmrSignatureStatus.Pending)))
            .OrderBy(header => header.Number)
            .Take(500)
            .ToListAsync(cancellationToken);

        var items = new List<EmrSignOffItemDto>();
        foreach (var header in headers)
        {
            foreach (var record in header.Records.Where(record => record.Status == EmrRecordStatus.Active))
            {
                foreach (var signature in record.Signatures
                    .Where(signature => signature.Status == EmrSignatureStatus.Pending)
                    .OrderBy(signature => signature.SequenceNumber))
                {
                    if (myRoleNames is not null && !myRoleNames.Contains(signature.RoleName))
                    {
                        continue;
                    }
                    items.Add(new EmrSignOffItemDto(
                        header.Id,
                        header.Number,
                        header.DefinitionCode,
                        header.KeyText,
                        header.Status,
                        record.Id,
                        record.Name,
                        signature.Id,
                        signature.SignatureClass,
                        signature.RoleName,
                        signature.SequenceNumber,
                        signature.Timeline,
                        signature.IsBlocking,
                        signature.Reason));
                }
            }
        }
        return items;
    }

    public async Task<IReadOnlyList<EmrExceptionItemDto>> ExceptionsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var headers = await db.EmrHeaders
            .AsNoTracking()
            .Include(header => header.Records)
            .ThenInclude(record => record.Signatures)
            .Where(header => header.Records.Any(record => record.IsException))
            .OrderByDescending(header => header.Number)
            .Take(500)
            .ToListAsync(cancellationToken);
        return headers
            .SelectMany(header => header.Records
                .Where(record => record.IsException)
                .Select(record => new EmrExceptionItemDto(
                    header.Id,
                    header.Number,
                    header.KeyText,
                    header.Status,
                    record.Id,
                    record.Name,
                    record.Status,
                    record.CreatedBy,
                    record.CreatedAtUtc,
                    record.Signatures.Count(signature => signature.Status == EmrSignatureStatus.Pending))))
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToList();
    }

    public async Task<EmrProductionGateDto> ProductionGateAsync(Guid headerId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var header = await LoadAsync(headerId, track: false, cancellationToken);
        var openSignatures = header.Records
            .Where(record => record.Status == EmrRecordStatus.Active)
            .SelectMany(record => record.Signatures
                .Where(signature => signature.BlocksProduction)
                .Select(signature => $"{record.Name}: {signature.SignatureClass} ({signature.RoleName})"))
            .ToList();
        var canContinue = openSignatures.Count == 0 && header.Status is not (EmrHeaderStatus.Cancelled or EmrHeaderStatus.Blocked);
        return new EmrProductionGateDto(header.Id, header.Number, canContinue, openSignatures);
    }

    public async Task<EmrIntegrityDto> VerifyAsync(Guid headerId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Read, cancellationToken);
        var header = await LoadAsync(headerId, track: false, cancellationToken);
        var problems = new List<string>();
        var signaturesChecked = 0;
        foreach (var record in header.Records)
        {
            var signedSignatures = record.Signatures
                .Where(signature => signature.Status == EmrSignatureStatus.Signed)
                .OrderBy(signature => signature.SignedAtUtc)
                .ThenBy(signature => signature.Id)
                .ToList();
            string? previousHash = null;
            foreach (var signature in signedSignatures)
            {
                signaturesChecked++;
                if (!signature.IsIntact)
                {
                    problems.Add($"{record.Name}: the {signature.SignatureClass} signature of {signature.SignerUserName} does not match its hash.");
                }
                if (signature.PreviousSignatureHash != previousHash)
                {
                    problems.Add($"{record.Name}: the chain of signatures is broken at the {signature.SignatureClass} signature.");
                }
                previousHash = signature.SignatureHash;
            }
            var hasPendingSignature = record.Signatures.Any(signature => signature.Status == EmrSignatureStatus.Pending);
            if (signedSignatures.Count > 0
                && !hasPendingSignature
                && signedSignatures[^1].RecordDigest != ElectronicSignature.DigestOf(record.SignedContent()))
            {
                problems.Add($"{record.Name}: the record was changed after it was last signed.");
            }
        }
        return new EmrIntegrityDto(header.Id, header.Number, header.Records.Count, signaturesChecked, problems.Count == 0, problems);
    }

    // ---- writing --------------------------------------------------------------------------------

    public async Task<EmrReportDto> OpenAsync(OpenEmrReportRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Record, cancellationToken);
        var definitionCode = (request.DefinitionCode ?? "").Trim().ToUpperInvariant();
        var definition = await db.EmrDefinitions
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Code == definitionCode, cancellationToken)
            ?? throw new ValidationFailedException("definitionCode", $"Electronic record definition {definitionCode} not found.");
        if (!definition.IsActive)
        {
            throw new ConflictException($"Definition {definition.Code} is retired and cannot be used for new reports.");
        }

        string? orderNumber = null;
        if (request.ProductionOrderId is { } orderId)
        {
            orderNumber = await db.ProductionOrders
                .AsNoTracking()
                .Where(order => order.Id == orderId)
                .Select(order => order.Number)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ValidationFailedException("productionOrderId", "Production order not found.");
        }

        var number = await DocumentNumbering.NextAsync(
            NumberPrefix,
            clock.UtcNow,
            db.EmrHeaders.IgnoreQueryFilters().Select(existing => existing.Number),
            db.EmrHeaders.Local.Select(existing => existing.Number),
            cancellationToken);
        var header = new EmrHeader(
            number,
            definition,
            request.KeyValues ?? new Dictionary<string, string>(),
            request.Description,
            request.ProductionOrderId,
            orderNumber,
            guard.ActorName,
            clock.UtcNow);

        var keyInUse = await db.EmrHeaders.AnyAsync(
            existing => existing.EmrDefinitionId == definition.Id && existing.KeyText == header.KeyText,
            cancellationToken);
        if (keyInUse)
        {
            throw new ConflictException($"A report with the key {header.KeyText} already exists for {definition.Code}.");
        }
        db.EmrHeaders.Add(header);
        audit.Record(AuditAction.Created, nameof(EmrHeader), header.Id.ToString(), $"Opened electronic record {header.Number} ({header.KeyText})");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<SaveEmrRecordResult> SaveRecordAsync(
        Guid headerId,
        SaveEmrRecordRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Record, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        var definition = await db.EmrDefinitions
            .AsNoTracking()
            .Include(existing => existing.Records)
            .ThenInclude(record => record.Fields)
            .FirstAsync(existing => existing.Id == header.EmrDefinitionId, cancellationToken);
        var recordDefinition = definition.Records.FirstOrDefault(
            existing => string.Equals(existing.Name, request.RecordName?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ValidationFailedException("recordName", $"Definition {definition.Code} has no record {request.RecordName}.");

        EmrSignatureDefinition? signatureDefinition = null;
        if (recordDefinition.SignatureDefinitionId is { } signatureDefinitionId)
        {
            signatureDefinition = await db.EmrSignatureDefinitions
                .AsNoTracking()
                .Include(existing => existing.Steps)
                .FirstAsync(existing => existing.Id == signatureDefinitionId, cancellationToken);
        }

        var record = header.AddRecord(
            recordDefinition,
            signatureDefinition,
            request.Values ?? new Dictionary<string, string?>(),
            request.IsException,
            guard.ActorName,
            clock.UtcNow);
        if (record is null)
        {
            return new SaveEmrRecordResult(false, null, header.Status, false);
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(EmrHeader),
            header.Id.ToString(),
            $"Saved record {record.Name}{(record.IsException ? " (exception)" : "")} in {header.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return new SaveEmrRecordResult(true, record.Id, header.Status, header.ProductionBlockingSignatures.Any());
    }

    public async Task<EmrReportDto> CorrectValueAsync(
        Guid headerId,
        Guid recordId,
        CorrectEmrValueRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Manage, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.CorrectFieldValue(recordId, request.FieldName, request.NewValue, request.Reason, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> AnnotateAsync(Guid headerId, EmrAnnotationRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Record, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.AddAnnotation(request.RecordId, EmrAnnotationKind.Comment, request.Text, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> CancelRecordAsync(
        Guid headerId,
        Guid recordId,
        EmrReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Manage, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.CancelRecord(recordId, request.Reason, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> ReactivateRecordAsync(
        Guid headerId,
        Guid recordId,
        EmrReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Manage, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.ReactivateRecord(recordId, request.Reason, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> RequestSignatureAsync(
        Guid headerId,
        Guid recordId,
        RequestEmrSignatureRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Record, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        var roleName = (request.RoleName ?? "").Trim();
        var roleExists = (await userDirectory.RoleNamesAsync(cancellationToken))
            .Contains(roleName, StringComparer.OrdinalIgnoreCase);
        if (!roleExists)
        {
            throw new ValidationFailedException("roleName", $"Role {roleName} does not exist.");
        }
        header.RequestSignature(
            recordId,
            request.SignatureClass,
            roleName,
            request.IsBlocking,
            request.Timeline,
            request.Reason,
            guard.ActorName,
            clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> SignAsync(
        Guid headerId,
        Guid recordId,
        Guid signatureId,
        SignEmrRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Sign, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        if (currentUser.UserId is not { } userId)
        {
            throw new UnauthenticatedException();
        }
        await RequirePasswordAsync(request.Password, cancellationToken);
        var roleNames = await RoleNamesOfCurrentUserAsync(cancellationToken);
        var signature = header.Sign(
            recordId,
            signatureId,
            userId,
            guard.ActorName,
            roleNames,
            enforceSequence: false,
            request.Comment,
            clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(EmrHeader),
            header.Id.ToString(),
            $"{guard.ActorName} signed {signature.SignatureClass} on {header.FindRecord(recordId).Name} in {header.Number}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> CancelSignatureAsync(
        Guid headerId,
        Guid recordId,
        Guid signatureId,
        EmrReasonRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Manage, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.CancelSignature(recordId, signatureId, request.Reason, guard.ActorName, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    public async Task<EmrReportDto> ChangeStatusAsync(
        Guid headerId,
        ChangeEmrStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ElectronicRecords.Manage, cancellationToken);
        var header = await LoadAsync(headerId, track: true, cancellationToken);
        await RequirePasswordAsync(request.Password, cancellationToken);
        header.ChangeStatus(request.NewStatus, request.Annotation, guard.ActorName, clock.UtcNow);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(EmrHeader),
            header.Id.ToString(),
            $"Report {header.Number} is now {header.Status}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(header);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private async Task<EmrHeader> LoadAsync(Guid headerId, bool track, CancellationToken cancellationToken)
    {
        var headers = db.EmrHeaders
            .Include(header => header.Records).ThenInclude(record => record.Values).ThenInclude(value => value.Changes)
            .Include(header => header.Records).ThenInclude(record => record.Signatures)
            .Include(header => header.Annotations)
            .AsSplitQuery()
            .AsQueryable();
        if (!track)
        {
            headers = headers.AsNoTracking();
        }
        return await headers.FirstOrDefaultAsync(header => header.Id == headerId, cancellationToken)
            ?? throw new NotFoundException("Electronic record", headerId);
    }

    private async Task RequirePasswordAsync(string? password, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            throw new UnauthenticatedException();
        }
        if (!await passwordVerifier.VerifyCurrentUserAsync(password, cancellationToken))
        {
            throw new ValidationFailedException("password", "The password is not correct. Nothing was changed.");
        }
    }

    private async Task<IReadOnlyCollection<string>> RoleNamesOfCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            throw new UnauthenticatedException();
        }
        return await userDirectory.RoleNamesOfUserAsync(userId, cancellationToken);
    }

    private static EmrReportSummaryDto Summary(EmrHeader header, int recordCount, int openSignatureCount)
    {
        return new EmrReportSummaryDto(
            header.Id,
            header.Number,
            header.DefinitionCode,
            header.DefinitionName,
            header.KeyText,
            header.OrderNumber,
            header.Status,
            recordCount,
            openSignatureCount,
            header.OpenedBy,
            header.OpenedAtUtc,
            header.ClosedAtUtc,
            header.RetainUntilUtc);
    }

    private static EmrReportDto ToDto(EmrHeader header)
    {
        var openSignatureCount = header.Records
            .Where(record => record.Status == EmrRecordStatus.Active)
            .SelectMany(record => record.Signatures)
            .Count(signature => signature.Status == EmrSignatureStatus.Pending);
        var records = header.Records
            .OrderBy(record => record.BreakdownCode, BreakdownCodeComparer.Instance)
            .ThenBy(record => record.CreatedAtUtc)
            .Select(record => new EmrRecordDto(
                record.Id,
                record.Name,
                record.BreakdownCode,
                record.IsException,
                record.Status,
                record.CreatedBy,
                record.CreatedAtUtc,
                record.Values
                    .OrderBy(value => value.FieldName, StringComparer.Ordinal)
                    .Select(value => new EmrFieldValueDto(value.FieldName, value.FieldType, value.Value, value.AllowEdit, value.Changes.Count))
                    .ToList(),
                record.Signatures
                    .OrderBy(signature => signature.SequenceNumber)
                    .ThenBy(signature => signature.StepCode, StringComparer.Ordinal)
                    .Select(ToDto)
                    .ToList()))
            .ToList();
        var annotations = header.Annotations
            .OrderBy(annotation => annotation.CreatedAtUtc)
            .ThenBy(annotation => annotation.Id)
            .Select(annotation => new EmrAnnotationDto(
                annotation.Id,
                annotation.EmrRecordId,
                annotation.Kind,
                annotation.Text,
                annotation.CreatedBy,
                annotation.CreatedAtUtc))
            .ToList();
        return new EmrReportDto(Summary(header, header.Records.Count, openSignatureCount), header.Description, records, annotations, header.Version);
    }

    private static EmrSignatureDto ToDto(EmrSignature signature)
    {
        return new EmrSignatureDto(
            signature.Id,
            signature.StepCode,
            signature.SignatureClass,
            signature.RoleName,
            signature.SequenceNumber,
            signature.Timeline,
            signature.IsBlocking,
            signature.IsRequested,
            signature.Reason,
            signature.Status,
            signature.SignerUserName,
            signature.SignedAtUtc,
            signature.Comment,
            signature.IsIntact);
    }
}
