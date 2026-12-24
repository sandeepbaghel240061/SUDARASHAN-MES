using MES.Domain.ProcessEngine;

namespace MES.ProcessEngine;

// ---- test cases -------------------------------------------------------------------------------

public sealed record RunTestsRequest(string GraphJson);

public sealed record ProcessTestResultDto(
    string TestCaseId,
    string TestCaseName,
    bool Passed,
    string ActualStatus,
    int StepsRun,
    IReadOnlyList<string> Failures);

public sealed record ProcessTestRunDto(
    int Total,
    int Passed,
    int Failed,
    IReadOnlyList<ProcessTestResultDto> Results);

// ---- search and where-used --------------------------------------------------------------------

public sealed record ProcessSearchHitDto(
    string ProcessCode,
    string ProcessName,
    int VersionNumber,
    ProcessVersionStatus VersionStatus,
    string? NodeId,
    string? NodeName,
    /// <summary>What matched: "Step name", "Step type", "Setting: {name}", "Connection condition", "Variable", "Test case".</summary>
    string MatchedIn,
    string Snippet);

public sealed record ProcessUsageDto(
    string ProcessCode,
    string ProcessName,
    int VersionNumber,
    ProcessVersionStatus VersionStatus,
    string NodeId,
    string NodeName);

public sealed record ProcessTriggerUsageDto(Guid TriggerId, ProcessTriggerKind Kind, bool IsActive, string? EventName);

public sealed record ProcessRuleUsageDto(string RuleCode, string RuleName, RuleStatus Status, string TriggerPoint);

public sealed record ProcessWhereUsedDto(
    string ProcessCode,
    /// <summary>Steps of other processes (newest design of each version that is a draft or released) that start this process as a subprocess.</summary>
    IReadOnlyList<ProcessUsageDto> CalledByProcesses,
    /// <summary>The processes this one calls as subprocesses (from its newest design).</summary>
    IReadOnlyList<string> CallsProcesses,
    IReadOnlyList<ProcessTriggerUsageDto> Triggers,
    IReadOnlyList<ProcessRuleUsageDto> StartedByRules,
    int RunningInstances,
    int TotalInstances);

// ---- packages (import and export) -------------------------------------------------------------

public sealed record ProcessPackageDto(
    /// <summary>Version of the package layout, so later builders can read old packages.</summary>
    int FormatVersion,
    string Code,
    string Name,
    string? Description,
    string? Category,
    bool IsTemplate,
    string GraphJson,
    int SourceVersionNumber,
    string? ChangeNote,
    string ExportedBy,
    DateTimeOffset ExportedAtUtc,
    /// <summary>Codes of the processes the design calls as subprocesses; they must exist where the package is imported.</summary>
    IReadOnlyList<string> RequiredProcesses,
    /// <summary>SHA-256 of the design, to detect a package that was changed by hand.</summary>
    string Checksum,
    /// <summary>The published custom operations, tables, functions and forms the process needs. They arrive as drafts and must be published (by a second person).</summary>
    IReadOnlyList<MES.ProcessEngine.Custom.CustomItemPackageDto>? CustomItems = null,
    /// <summary>SHA-256 of the custom items, to detect a package that was changed by hand.</summary>
    string? CustomItemsChecksum = null);

public sealed record ImportPackageRequest(
    ProcessPackageDto Package,
    /// <summary>Import under another code (always creates a new process). Empty: use the code in the package.</summary>
    string? NewCode);

public sealed record ImportPackageResultDto(
    string ProcessCode,
    bool CreatedProcess,
    int VersionNumber,
    IReadOnlyList<string> MissingProcesses,
    IReadOnlyList<GraphIssueDto> Issues,
    /// <summary>Custom items saved as drafts by the import, for example "Table CT-LOG".</summary>
    IReadOnlyList<string>? ImportedCustomItems = null);
