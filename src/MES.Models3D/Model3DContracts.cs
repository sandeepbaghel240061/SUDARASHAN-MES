using MES.Domain.Models3D;

namespace MES.Models3D;

// ---- requests -------------------------------------------------------------------------------------

public sealed record Model3DUploadRequest(
    string Code,
    string Name,
    string? Description,
    string Revision,
    string FileName,
    byte[] Content);

public sealed record Model3DReplaceFileRequest(string FileName, string Revision, byte[] Content);

public sealed record Model3DUpdateRequest(string Name, string? Description, string Revision);

public sealed record Model3DLinkRequest(Model3DTargetKind TargetKind, string TargetCode);

public sealed record Model3DAnnotationRequest(
    int StepNumber,
    string Title,
    string? Instruction,
    string? AnchorPosition,
    string? HighlightPart,
    string? CameraPosition,
    string? CameraTarget);

// ---- results --------------------------------------------------------------------------------------

public sealed record Model3DSummaryDto(
    Guid Id,
    string Code,
    string Name,
    string Revision,
    long SizeBytes,
    int PartCount,
    int LinkCount,
    int StepCount,
    bool IsActive);

public sealed record Model3DLinkDto(Guid Id, Model3DTargetKind TargetKind, string TargetCode);

public sealed record Model3DAnnotationDto(
    Guid Id,
    int StepNumber,
    string Title,
    string? Instruction,
    string? AnchorPosition,
    string? HighlightPart,
    string? CameraPosition,
    string? CameraTarget);

public sealed record Model3DDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string Revision,
    string FileName,
    long SizeBytes,
    string ContentSha256,
    IReadOnlyList<string> PartNames,
    bool IsActive,
    IReadOnlyList<Model3DLinkDto> Links,
    IReadOnlyList<Model3DAnnotationDto> Annotations);

/// <summary>The file of a model, with the tag that identifies this exact version of it.</summary>
public sealed record Model3DFileDto(string FileName, string ContentSha256, byte[] Content);
