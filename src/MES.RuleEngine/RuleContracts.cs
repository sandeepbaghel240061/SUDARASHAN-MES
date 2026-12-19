using MES.Domain.ProcessEngine;
using MES.Domain.Quality;

namespace MES.RuleEngine;

public sealed record BusinessRuleDto(
    Guid Id,
    Guid Version,
    string Code,
    string Name,
    string? Description,
    string TriggerPoint,
    string ConditionExpression,
    RuleAction Action,
    string Message,
    string? ActionTarget,
    DefectSeverity? Severity,
    int Priority,
    Guid? PlantId,
    RuleStatus Status,
    int RevisionNumber,
    string LastEditedBy,
    string? ActivatedBy,
    DateTimeOffset? ActivatedAtUtc);

public sealed record RuleFilter(string? TriggerPoint, RuleStatus? Status, string? Search);

public sealed record RuleRequest(
    string Code,
    string Name,
    string? Description,
    string TriggerPoint,
    string ConditionExpression,
    RuleAction Action,
    string Message,
    string? ActionTarget,
    DefectSeverity? Severity,
    int Priority,
    Guid? PlantId,
    /// <summary>The version the editor loaded (update only).</summary>
    Guid? Version);

public sealed record RuleFactDto(string Name, string Description);

public sealed record TriggerPointDto(string Code, string Title, string Description, IReadOnlyList<RuleFactDto> Facts);

public sealed record RuleTestRequest(
    string ConditionExpression,
    /// <summary>The facts to test with: name to value as text (numbers, true/false and ISO dates are recognised).</summary>
    Dictionary<string, string> Facts);

public sealed record RuleTestResultDto(bool IsValid, bool? Result, string? Error);

public sealed record RuleEvaluationFilter(string? RuleCode, string? TriggerPoint, DateTimeOffset? FromUtc, int Take);

public sealed record RuleEvaluationDto(
    Guid Id,
    string RuleCode,
    int RuleRevision,
    string TriggerPoint,
    RuleAction Action,
    string? EntityType,
    string? EntityReference,
    string Message,
    string FactsJson,
    string? Result,
    DateTimeOffset EvaluatedAtUtc,
    string Actor,
    bool IsArchived);
