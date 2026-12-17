using MES.Domain.MasterData;
using MES.Domain.Organization;

namespace MES.Application.MasterData;

public sealed record UomDto(
    Guid Id,
    string Code,
    string Name,
    UomCategory Category,
    int DecimalPlaces,
    bool IsActive,
    Guid Version);
public sealed record UomRequest(
    string Code,
    string Name,
    UomCategory Category,
    int DecimalPlaces,
    Guid? Version = null);
public sealed record UomConversionDto(
    Guid Id,
    Guid FromUomId,
    string FromCode,
    Guid ToUomId,
    string ToCode,
    decimal Factor);
public sealed record UomConversionRequest(Guid FromUomId, Guid ToUomId, decimal Factor);
public sealed record ConvertQuantityResult(
    decimal Quantity,
    string FromCode,
    decimal Result,
    string ToCode,
    decimal Factor);

public sealed record ProductFamilyDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    IndustryType Industry,
    bool IsActive,
    Guid Version);
public sealed record ProductFamilyRequest(
    string Code,
    string Name,
    string? Description,
    IndustryType Industry,
    Guid? Version = null);

public sealed record MaterialDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    MaterialType Type,
    Guid BaseUomId,
    string BaseUomCode,
    Guid? ProductFamilyId,
    bool IsLotControlled,
    bool IsSerialControlled,
    int? ShelfLifeDays,
    string? ErpReference,
    MaterialStatus Status,
    Guid Version);
public sealed record MaterialRequest(
    string Code,
    string Name,
    string? Description,
    MaterialType Type,
    Guid BaseUomId,
    Guid? ProductFamilyId,
    bool IsLotControlled,
    bool IsSerialControlled,
    int? ShelfLifeDays,
    string? ErpReference,
    Guid? Version = null);

public sealed record PartnerDto(
    Guid Id,
    string Code,
    string Name,
    string? ContactName,
    string? Email,
    string? Phone,
    string? CountryCode,
    string? ErpReference,
    bool IsActive,
    SupplierApprovalStatus? ApprovalStatus,
    Guid Version);
public sealed record PartnerRequest(
    string Code,
    string Name,
    string? ContactName,
    string? Email,
    string? Phone,
    string? CountryCode,
    string? ErpReference,
    Guid? Version = null);

public sealed record OperatorDto(
    Guid Id,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    Guid? PlantId,
    string? BadgeId,
    Guid? UserId,
    bool IsActive,
    Guid Version);
public sealed record OperatorRequest(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    Guid? PlantId,
    string? BadgeId,
    Guid? UserId,
    Guid? Version = null);

public sealed record ToolDto(
    Guid Id,
    string Code,
    string Name,
    string? ToolType,
    string? SerialNumber,
    Guid? PlantId,
    DateOnly? CalibrationDueOn,
    ToolStatus Status,
    bool CalibrationOverdue,
    Guid Version);
public sealed record ToolRequest(
    string Code,
    string Name,
    string? ToolType,
    string? SerialNumber,
    Guid? PlantId,
    DateOnly? CalibrationDueOn,
    Guid? Version = null);

public sealed record OperationDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    OperationType Type,
    decimal SetupTimeSeconds,
    decimal CycleTimeSeconds,
    Guid? DefaultWorkCenterId,
    bool RequiresQualityCheck,
    bool IsActive,
    Guid Version);
public sealed record OperationRequest(
    string Code,
    string Name,
    string? Description,
    OperationType Type,
    decimal SetupTimeSeconds,
    decimal CycleTimeSeconds,
    Guid? DefaultWorkCenterId,
    bool RequiresQualityCheck,
    Guid? Version = null);

public sealed record ProductSummaryDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ProductFamilyId,
    string? ProductFamilyCode,
    IndustryType Industry,
    bool IsActive,
    string? ReleasedRevision);
public sealed record ProductDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? ProductFamilyId,
    Guid BaseUomId,
    Guid? MaterialId,
    IndustryType Industry,
    bool IsActive,
    IReadOnlyList<ProductRevisionDto> Revisions,
    IReadOnlyList<ProductVariantDto> Variants,
    Guid Version);
public sealed record ProductRequest(
    string Code,
    string Name,
    string? Description,
    Guid? ProductFamilyId,
    Guid BaseUomId,
    Guid? MaterialId,
    IndustryType Industry,
    Guid? Version = null);
public sealed record ProductRevisionDto(
    Guid Id,
    string RevisionCode,
    string? ChangeDescription,
    RevisionStatus Status,
    DateTimeOffset? EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string? SubmittedBy,
    DateTimeOffset? SubmittedAtUtc,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc,
    string? ReviewComment,
    string? CreatedBy,
    DateTimeOffset CreatedAtUtc);
public sealed record RevisionRequest(string RevisionCode, string? ChangeDescription, DateTimeOffset? EffectiveFrom);
public sealed record ReviewRequest(string? Comment);
public sealed record ProductVariantDto(Guid Id, string Code, string Name, string? Description, string? Attributes);
public sealed record VariantRequest(string Code, string Name, string? Description, string? Attributes);

public sealed record ImportResult(int Created, int Updated, IReadOnlyList<ImportError> Errors)
{
    public bool Succeeded => Errors.Count == 0;
}
public sealed record ImportError(int Line, string Message);
