using System.Security.Cryptography;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Models3D;
using MES.Shared.Paging;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Models3D;

/// <summary>Settings of the 3D model store.</summary>
public sealed class Model3DOptions
{
    /// <summary>Largest model file accepted. Files are stored in the production database, so keep this modest and
    /// reduce big CAD exports (decimate, compress) before upload.</summary>
    public long MaxFileBytes { get; init; } = 50L * 1024 * 1024;
}

public interface IModel3DService
{
    Task<PagedResult<Model3DSummaryDto>> ListAsync(PageRequest page, string? search, CancellationToken cancellationToken = default);
    Task<Model3DDto> GetAsync(Guid modelId, CancellationToken cancellationToken = default);

    /// <summary>The active models shown with a product, routing, operation, machine or tool.</summary>
    Task<IReadOnlyList<Model3DSummaryDto>> FindForTargetAsync(Model3DTargetKind targetKind, string targetCode, CancellationToken cancellationToken = default);

    /// <summary>The bytes of the model file, for the viewer.</summary>
    Task<Model3DFileDto> GetFileAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<Model3DDto> UploadAsync(Model3DUploadRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> ReplaceFileAsync(Guid modelId, Model3DReplaceFileRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> UpdateAsync(Guid modelId, Model3DUpdateRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> SetActiveAsync(Guid modelId, bool isActive, CancellationToken cancellationToken = default);

    Task<Model3DDto> LinkAsync(Guid modelId, Model3DLinkRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> UnlinkAsync(Guid modelId, Guid linkId, CancellationToken cancellationToken = default);

    Task<Model3DDto> AddAnnotationAsync(Guid modelId, Model3DAnnotationRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> UpdateAnnotationAsync(Guid modelId, Guid annotationId, Model3DAnnotationRequest request, CancellationToken cancellationToken = default);
    Task<Model3DDto> RemoveAnnotationAsync(Guid modelId, Guid annotationId, CancellationToken cancellationToken = default);
}

internal sealed class Model3DService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    Model3DOptions options) : IModel3DService
{
    public async Task<PagedResult<Model3DSummaryDto>> ListAsync(PageRequest page, string? search, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Read, cancellationToken);
        var models = db.Models3D.AsNoTracking().Include(model => model.Links).Include(model => model.Annotations).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            models = models.Where(model =>
                EF.Functions.Like(model.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(model.Name.ToUpper(), pattern, "\\"));
        }
        var total = await models.CountAsync(cancellationToken);
        var pageOfModels = await models
            .OrderBy(model => model.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var summaries = pageOfModels.Select(ToSummary).ToList();
        return new PagedResult<Model3DSummaryDto>(summaries, total, page.SafePage, page.SafePageSize);
    }

    public async Task<Model3DDto> GetAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Read, cancellationToken);
        var model = await LoadModelAsync(modelId, track: false, cancellationToken);
        return ToDto(model);
    }

    public async Task<IReadOnlyList<Model3DSummaryDto>> FindForTargetAsync(
        Model3DTargetKind targetKind,
        string targetCode,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Read, cancellationToken);
        var normalizedCode = (targetCode ?? string.Empty).Trim().ToUpperInvariant();
        var models = await db.Models3D
            .AsNoTracking()
            .Include(model => model.Links)
            .Include(model => model.Annotations)
            .Where(model => model.IsActive
                && model.Links.Any(link => link.TargetKind == targetKind && link.TargetCode == normalizedCode))
            .OrderBy(model => model.Code)
            .ToListAsync(cancellationToken);
        return models.Select(ToSummary).ToList();
    }

    public async Task<Model3DFileDto> GetFileAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Read, cancellationToken);
        var model = await db.Models3D.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == modelId, cancellationToken)
            ?? throw new NotFoundException("3D model", modelId);
        var content = await db.Model3DContents.AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Model3DId == modelId, cancellationToken)
            ?? throw new NotFoundException("3D model file", modelId);
        return new Model3DFileDto(model.FileName, model.ContentSha256, content.Bytes);
    }

    public async Task<Model3DDto> UploadAsync(Model3DUploadRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var inspection = InspectFile(request.Content);
        var model = new Model3D(
            request.Code,
            request.Name,
            request.Description,
            request.Revision,
            request.FileName,
            request.Content.LongLength,
            ComputeSha256(request.Content),
            inspection.PartNames);
        var codeInUse = await db.Models3D.AnyAsync(existing => existing.Code == model.Code, cancellationToken);
        if (codeInUse)
        {
            throw new ConflictException($"A 3D model with code {model.Code} already exists.");
        }
        db.Models3D.Add(model);
        db.Model3DContents.Add(new Model3DContent(model.Id, request.Content));
        audit.Record(AuditAction.Created, nameof(Model3D), model.Id.ToString(), $"Uploaded 3D model {model.Code} ({model.SizeBytes} bytes)");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> ReplaceFileAsync(Guid modelId, Model3DReplaceFileRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var inspection = InspectFile(request.Content);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        var content = await db.Model3DContents.FirstOrDefaultAsync(existing => existing.Model3DId == modelId, cancellationToken)
            ?? throw new NotFoundException("3D model file", modelId);
        model.ReplaceFile(request.FileName, request.Content.LongLength, ComputeSha256(request.Content), inspection.PartNames, request.Revision);
        content.Replace(request.Content);

        var annotationsWithMissingParts = model.Annotations
            .Count(annotation => annotation.HighlightPart is not null && !model.PartNameList.Contains(annotation.HighlightPart));
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Model3D),
            model.Id.ToString(),
            $"Replaced file of 3D model {model.Code} with revision {model.Revision}; {annotationsWithMissingParts} annotation(s) highlight a part that no longer exists");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> UpdateAsync(Guid modelId, Model3DUpdateRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        model.UpdateDetails(request.Name, request.Description, request.Revision);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> SetActiveAsync(Guid modelId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        model.SetActive(isActive);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Model3D),
            model.Id.ToString(),
            $"{(isActive ? "Activated" : "Retired")} 3D model {model.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> LinkAsync(Guid modelId, Model3DLinkRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        var link = model.Link(request.TargetKind, request.TargetCode);
        db.Model3DLinks.Add(link);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> UnlinkAsync(Guid modelId, Guid linkId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        model.Unlink(linkId);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> AddAnnotationAsync(Guid modelId, Model3DAnnotationRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        var annotation = model.AddAnnotation(
            request.StepNumber, request.Title, request.Instruction, request.AnchorPosition,
            request.HighlightPart, request.CameraPosition, request.CameraTarget);
        db.Model3DAnnotations.Add(annotation);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> UpdateAnnotationAsync(
        Guid modelId,
        Guid annotationId,
        Model3DAnnotationRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        model.UpdateAnnotation(
            annotationId, request.StepNumber, request.Title, request.Instruction, request.AnchorPosition,
            request.HighlightPart, request.CameraPosition, request.CameraTarget);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    public async Task<Model3DDto> RemoveAnnotationAsync(Guid modelId, Guid annotationId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Models3D.Manage, cancellationToken);
        var model = await LoadModelAsync(modelId, track: true, cancellationToken);
        model.RemoveAnnotation(annotationId);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(model);
    }

    // ---- helpers --------------------------------------------------------------------------------

    private GlbInspection InspectFile(byte[] content)
    {
        if (content.LongLength > options.MaxFileBytes)
        {
            throw new ValidationFailedException(
                "File",
                $"The model is {content.LongLength / 1024 / 1024} MB; the limit is {options.MaxFileBytes / 1024 / 1024} MB. Reduce the model before uploading.");
        }
        try
        {
            return GlbReader.Inspect(content);
        }
        catch (MES.Domain.Common.DomainException exception)
        {
            throw new ValidationFailedException("File", exception.Message);
        }
    }

    private static string ComputeSha256(byte[] content)
    {
        return Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
    }

    private async Task<Model3D> LoadModelAsync(Guid modelId, bool track, CancellationToken cancellationToken)
    {
        var models = db.Models3D.Include(model => model.Links).Include(model => model.Annotations).AsQueryable();
        if (!track)
        {
            models = models.AsNoTracking();
        }
        return await models.FirstOrDefaultAsync(model => model.Id == modelId, cancellationToken)
            ?? throw new NotFoundException("3D model", modelId);
    }

    private static Model3DSummaryDto ToSummary(Model3D model)
    {
        return new Model3DSummaryDto(
            model.Id,
            model.Code,
            model.Name,
            model.Revision,
            model.SizeBytes,
            model.PartNameList.Count,
            model.Links.Count,
            model.Annotations.Count(annotation => annotation.StepNumber > 0),
            model.IsActive);
    }

    private static Model3DDto ToDto(Model3D model)
    {
        return new Model3DDto(
            model.Id,
            model.Code,
            model.Name,
            model.Description,
            model.Revision,
            model.FileName,
            model.SizeBytes,
            model.ContentSha256,
            model.PartNameList,
            model.IsActive,
            model.Links
                .OrderBy(link => link.TargetKind).ThenBy(link => link.TargetCode)
                .Select(link => new Model3DLinkDto(link.Id, link.TargetKind, link.TargetCode))
                .ToList(),
            model.Annotations
                .OrderBy(annotation => annotation.StepNumber == 0 ? int.MaxValue : annotation.StepNumber)
                .ThenBy(annotation => annotation.Title)
                .Select(annotation => new Model3DAnnotationDto(
                    annotation.Id,
                    annotation.StepNumber,
                    annotation.Title,
                    annotation.Instruction,
                    annotation.AnchorPosition,
                    annotation.HighlightPart,
                    annotation.CameraPosition,
                    annotation.CameraTarget))
                .ToList());
    }
}
