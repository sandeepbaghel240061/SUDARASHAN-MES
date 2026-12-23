using MES.Domain.Deployment;

namespace MES.Deployment;

// ---- environments ------------------------------------------------------------------------------

public sealed record EnvironmentDto(
    Guid Id,
    string Code,
    string Name,
    EnvironmentKind Kind,
    string? SiteName,
    string? Region,
    string? Address,
    string? SecretName,
    bool IsLocal,
    bool IsPrimary,
    bool RequiresApproval,
    bool IsActive,
    DateTimeOffset? LastNotificationAtUtc);

public sealed record EnvironmentRequest(
    string Code,
    string Name,
    EnvironmentKind Kind,
    string? SiteName,
    string? Region,
    string? Address,
    string? SecretName,
    bool IsPrimary,
    bool RequiresApproval);

// ---- projects ----------------------------------------------------------------------------------

public sealed record ProjectSummaryDto(
    Guid Id,
    string Code,
    string Name,
    string? FolderPath,
    string OwnerSiteCode,
    bool IsImported,
    int ItemCount,
    int LastBuildNumber);

public sealed record ProjectItemDto(
    Guid Id,
    DeploymentItemKind Kind,
    string Code,
    string Name,
    ProjectItemStatus Status,
    bool IsAutomaticDependency,
    int? LastPackagedBuild);

public sealed record ProjectDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string? FolderPath,
    string OwnerSiteCode,
    bool IsImported,
    int LastBuildNumber,
    IReadOnlyList<ProjectItemDto> Items,
    IReadOnlyList<string> RequiredProjectCodes);

public sealed record ProjectRequest(string Code, string Name, string? Description, string? FolderPath);

public sealed record AddProjectItemRequest(DeploymentItemKind Kind, string Code);

public sealed record RequiredProjectRequest(string ProjectCode);

public sealed record ItemSummaryDto(DeploymentItemKind Kind, string Code, string Name, string? Description);

/// <summary>What changed in an item since the last package was generated from the project.</summary>
public enum ItemChange
{
    /// <summary>Never put into a package.</summary>
    New = 1,
    Changed = 2,
    Unchanged = 3,
    /// <summary>The item no longer exists here (or has no released version). Packages cannot be generated until it is removed or ignored.</summary>
    Missing = 4,
    Ignored = 5,
}

public sealed record DetectedChangeDto(Guid ItemId, DeploymentItemKind Kind, string Code, string Name, ItemChange Change, string? Detail);

// ---- packages ----------------------------------------------------------------------------------

public sealed record GeneratePackageRequest(
    Guid ProjectId,
    PackageGenerationMethod Method,
    IReadOnlyList<Guid>? SelectedItemIds,
    string? CaseReference,
    string? Note);

public sealed record PackageSummaryDto(
    Guid Id,
    string ProjectCode,
    string ProjectName,
    int BuildNumber,
    PackageGenerationMethod Method,
    PackageOrigin Origin,
    string SourceSite,
    int ItemCount,
    int SizeBytes,
    string? CaseReference,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc);

public sealed record PackageItemDto(DeploymentItemKind Kind, string Code, string Name, string ContentHash);

public sealed record PackageDependencyDto(string ProjectCode, int BuildNumber);

public sealed record PackageDto(
    Guid Id,
    string ProjectCode,
    string ProjectName,
    int BuildNumber,
    PackageGenerationMethod Method,
    PackageOrigin Origin,
    string SourceSite,
    string Checksum,
    int SizeBytes,
    string? CaseReference,
    string? Note,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<PackageItemDto> Items,
    IReadOnlyList<PackageDependencyDto> Dependencies,
    IReadOnlyList<DeployedOnDto> DeployedOn);

/// <summary>Where a package was deployed (or marked as deployed) successfully.</summary>
public sealed record DeployedOnDto(string EnvironmentCode, DateTimeOffset DeployedAtUtc);

public sealed record PackageFilter(string? ProjectCode, PackageOrigin? Origin);

/// <summary>A package as written to a file or sent to another system.</summary>
public sealed record PackageFile(string Content, string Checksum);

/// <summary>How an item of a package relates to what this system has now.</summary>
public enum ItemRelation
{
    /// <summary>This system does not have the item.</summary>
    NotHere = 1,
    /// <summary>This system has the same content.</summary>
    Same = 2,
    /// <summary>This system has different content; deploying would change it.</summary>
    Different = 3,
    /// <summary>This system has different content and the difference came from a local change after the last deployment.</summary>
    LocallyChanged = 4,
}

public sealed record ItemComparisonDto(DeploymentItemKind Kind, string Code, string Name, ItemRelation Relation, IReadOnlyList<string> Differences);

public sealed record PackageComparisonDto(Guid PackageId, string ProjectCode, int BuildNumber, IReadOnlyList<ItemComparisonDto> Items);

// ---- actions -----------------------------------------------------------------------------------

public sealed record DeployRequest(
    Guid PackageId,
    string EnvironmentCode,
    bool WithDependencies,
    bool OverwriteLocalChanges,
    bool AllowOlderOverNewer,
    DateTimeOffset? ScheduledForUtc,
    string? Comment);

public sealed record RedeployRequest(bool ReprocessSucceededItems, bool OverwriteLocalChanges);

public sealed record SendRequest(Guid PackageId, string EnvironmentCode, bool DeployAfterSend);

public sealed record MarkDeployedRequest(Guid PackageId, string EnvironmentCode, string Reason);

public sealed record RollbackRequest(string Reason);

public sealed record ApproveActionRequest(string Password, string? Comment);

public sealed record RejectActionRequest(string Password, string Reason);

public sealed record ActionFilter(string? ProjectCode, string? EnvironmentCode, DeploymentActionStatus? Status, DeploymentActionType? Type);

/// <summary>The choices made when a deployment was requested.</summary>
public sealed record DeploymentOptions(
    bool WithDependencies,
    bool OverwriteLocalChanges,
    bool AllowOlderOverNewer,
    bool ReprocessSucceededItems,
    bool DeployAfterSend,
    string? Comment);

public sealed record ActionItemResultDto(DeploymentItemKind Kind, string ItemCode, ItemOutcome Outcome, string Message);

public sealed record ActionSummaryDto(
    Guid Id,
    Guid PackageId,
    string ProjectCode,
    int BuildNumber,
    string EnvironmentCode,
    DeploymentActionType Type,
    DeploymentActionStatus Status,
    string RequestedBy,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? ScheduledForUtc,
    DateTimeOffset? ProcessedAtUtc,
    string? ErrorDescription);

public sealed record ActionDto(
    Guid Id,
    Guid PackageId,
    string ProjectCode,
    int BuildNumber,
    string EnvironmentCode,
    DeploymentActionType Type,
    DeploymentActionStatus Status,
    DeploymentOptions Options,
    string RequestedBy,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? ScheduledForUtc,
    string? DecidedBy,
    DateTimeOffset? DecidedAtUtc,
    string? DecisionComment,
    DateTimeOffset? ProcessedAtUtc,
    string? ErrorDescription,
    Guid? RelatedActionId,
    string? RemoteReference,
    IReadOnlyList<ActionItemResultDto> Results);

// ---- global deployment view --------------------------------------------------------------------

public sealed record LandscapeCellDto(string EnvironmentCode, int? DeployedBuildNumber, DateTimeOffset? DeployedAtUtc, LandscapeState State);

public sealed record LandscapeRowDto(string ProjectCode, string ProjectName, int NewestBuildNumber, IReadOnlyList<LandscapeCellDto> Cells);

public sealed record LandscapeDto(IReadOnlyList<EnvironmentDto> Environments, IReadOnlyList<LandscapeRowDto> Rows);

public sealed record DeploymentNotificationRequest(string EnvironmentCode, string ProjectCode, int BuildNumber, DateTimeOffset DeployedAtUtc, string DeployedBy);

public sealed record DeploymentDashboardDto(
    int ProjectCount,
    int PackageCount,
    int ActionsPendingApproval,
    int ActionsScheduled,
    int FailedActions,
    int LocalOverrideCount,
    IReadOnlyList<ActionSummaryDto> RecentActions);

/// <summary>An item on this system whose content was changed locally after the Global Process Manager deployed it.</summary>
public sealed record LocalOverrideDto(
    DeploymentItemKind Kind,
    string Code,
    string ProjectCode,
    int DeployedBuildNumber,
    string SourceSite,
    DateTimeOffset DeployedAtUtc);
