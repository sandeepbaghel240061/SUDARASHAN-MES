using MES.Domain.Custom;

namespace MES.ProcessEngine.Custom.Projects;

public sealed record ProjectTemplateDto(string Code, string Name, string Description, IReadOnlyList<string> Contents);

public sealed record CreateProjectRequest(string TemplateCode, string ProjectCode, string Name, string? Description);

/// <summary>How one part of a project stands: Published, Draft (never published), Changed (published, with newer draft), Off, or Missing.</summary>
public sealed record ProjectPartDto(string Kind, string Code, string Name, string State);

public sealed record ProjectEnablementDto(Guid Id, Guid? PlantId, string? PlantName, string EnabledBy);

public sealed record ProjectExplorerDto(
    string Code,
    string Name,
    string? Description,
    CustomStatus Status,
    bool IsActive,
    bool HasUnpublishedChanges,
    int DraftRevision,
    int PublishedRevision,
    string? Template,
    IReadOnlyList<ProjectPartDto> Parts,
    /// <summary>What stops the project from being published or deployed right now; empty when it is ready.</summary>
    IReadOnlyList<string> Problems,
    IReadOnlyList<ProjectEnablementDto> Enablements,
    int MenuEntries,
    int Dashboards,
    int Settings);

public sealed record SetProjectEnabledRequest(Guid? PlantId, bool Enabled);

// ---- portal -----------------------------------------------------------------------------------

public sealed record ProjectMenuEntryDto(string Key, string Title, string? Group, ProjectMenuKind Kind, string Target);

public sealed record ProjectMenuDto(string Code, string Name, IReadOnlyList<ProjectMenuEntryDto> Entries);

public sealed record ParetoItemDto(string Label, decimal Value, decimal SharePercent, decimal CumulativePercent);

public sealed record DashboardTileValueDto(string Title, string Text, int RowsUsed, bool IsPartial, IReadOnlyList<ParetoItemDto>? Pareto = null);

public sealed record ProjectScreenDto(
    string ProjectCode,
    string ProjectName,
    string Key,
    string Title,
    ProjectMenuKind Kind,
    CustomFormInfoDto? Form,
    IReadOnlyList<CustomColumn>? Columns,
    IReadOnlyList<CustomRowDto>? Rows,
    IReadOnlyList<DashboardTileValueDto>? Tiles,
    string? ProcessCode,
    string? LinkTarget);

public sealed record StartProjectProcessResultDto(string InstanceNumber, string ProcessCode);

// ---- package ----------------------------------------------------------------------------------

public sealed record ProjectPackageDto(
    int FormatVersion,
    CustomItemPackageDto Project,
    IReadOnlyList<CustomItemPackageDto> Items,
    IReadOnlyList<ProcessPackageDto> Processes,
    /// <summary>Rules are not packaged (use the Global Process Manager); they must exist where the project is imported.</summary>
    IReadOnlyList<string> RequiredRules,
    string Checksum,
    string ExportedBy,
    DateTimeOffset ExportedAtUtc);

public sealed record ImportProjectRequest(ProjectPackageDto Package, string? NewCode);

public sealed record ImportProjectResultDto(
    string ProjectCode,
    IReadOnlyList<string> ImportedItems,
    IReadOnlyList<string> ImportedProcesses,
    IReadOnlyList<string> MissingRules);

public sealed record CopyProjectRequest(string NewCode, string NewName);
