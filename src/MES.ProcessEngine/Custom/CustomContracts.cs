using MES.Domain.Custom;

namespace MES.ProcessEngine.Custom;

public sealed record CustomItemSummaryDto(
    Guid Id,
    CustomKind Kind,
    string Code,
    string Name,
    string? Description,
    CustomStatus Status,
    bool IsActive,
    int DraftRevision,
    int PublishedRevision,
    bool HasUnpublishedChanges,
    string LastEditedBy,
    string? PublishedBy,
    DateTimeOffset? PublishedAtUtc);

public sealed record CustomItemDto(
    CustomItemSummaryDto Summary,
    Guid Version,
    string DraftJson,
    string? PublishedJson);

public sealed record SaveCustomItemRequest(string Name, string? Description, string BodyJson);

public sealed record TestFunctionRequest(string BodyJson, Dictionary<string, string>? Arguments);

public sealed record TestFunctionResultDto(bool Succeeded, string? Result, string? Error, IReadOnlyList<string> ExampleFailures);

public sealed record CustomRowDto(Guid Id, Guid Version, DateTimeOffset CreatedAtUtc, string? CreatedBy, Dictionary<string, object?> Values);

public sealed record CustomRowPageDto(IReadOnlyList<CustomRowDto> Rows, int Total, bool IsFiltered);

public sealed record CustomRowValuesRequest(Dictionary<string, string?> Values);

public sealed record ArchiveRowsRequest(int OlderThanDays);

public sealed record ArchiveRowsResultDto(int ArchivedRows);

public sealed record ArchivedRowDto(Guid Id, DateTimeOffset CreatedAtUtc, string? CreatedBy, Dictionary<string, object?> Values);

public sealed record SubmitFormRequest(Dictionary<string, string?> Values);

public sealed record SubmitFormResultDto(string Message, Guid? RowId, string? ProcessInstanceNumber);

/// <summary>What a published custom operation looks like to the designer (its settings become fields of the step).</summary>
public sealed record CustomOperationInfoDto(
    string Code,
    string Name,
    string? Description,
    string? Category,
    IReadOnlyList<CustomSetting> Settings,
    IReadOnlyList<string> Outcomes);

/// <summary>A custom item inside a package, so a process arrives in another environment with what it needs.</summary>
public sealed record CustomItemPackageDto(CustomKind Kind, string Code, string Name, string? Description, string BodyJson);

/// <summary>A published form as an operator sees it.</summary>
public sealed record CustomFormInfoDto(string Code, string Name, string? Description, CustomFormBody Body);
