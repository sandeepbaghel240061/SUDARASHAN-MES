using MES.Domain.Common;
using MES.Domain.ProcessEngine.Expressions;
using MES.Domain.Quality;

namespace MES.Domain.ProcessEngine;

/// <summary>What a business rule does when its condition is true.</summary>
public enum RuleAction
{
    /// <summary>Refuses the action (for example the operation completion or the material consumption).</summary>
    Block = 1,
    /// <summary>Lets the action happen and records a warning.</summary>
    Warn = 2,
    /// <summary>Lets the action happen and opens a quality nonconformance (deviation).</summary>
    CreateNonconformance = 3,
    /// <summary>Lets the action happen and starts a process (for example a deviation workflow).</summary>
    StartProcess = 4,
    /// <summary>Lets the action happen and notifies the users of a role.</summary>
    Notify = 5,
}

public enum RuleStatus
{
    /// <summary>New or changed; not evaluated until activated.</summary>
    Draft = 1,
    /// <summary>Evaluated at its trigger point.</summary>
    Active = 2,
    /// <summary>Switched off.</summary>
    Inactive = 3,
}

/// <summary>Values of a business rule as entered in the rule editor.</summary>
public sealed record BusinessRuleData(
    string Name,
    string? Description,
    string TriggerPoint,
    string ConditionExpression,
    RuleAction Action,
    string Message,
    string? ActionTarget,
    DefectSeverity? Severity,
    int Priority,
    Guid? PlantId);

/// <summary>
/// A business rule evaluated without recompiling the application, for example
/// <c>IF machine.status = "NOK" THEN BLOCK operation completion</c> or
/// <c>IF lot.isExpired THEN BLOCK material consumption</c>. A rule belongs to a trigger point (where the system asks
/// the rules), has a condition in the expression language over the facts of that trigger point, and an action.
/// A changed rule goes back to draft; activating it needs a second person (four-eyes principle), because a blocking
/// rule can stop production.
/// </summary>
public class BusinessRule : TenantEntity
{
    private BusinessRule() { }

    public BusinessRule(string code, BusinessRuleData data, string actor)
    {
        Code = Guard.Code(code, "Rule code");
        Status = RuleStatus.Draft;
        Apply(data, actor);
        RevisionNumber = 1;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>Where the rule is evaluated, for example "production.operation.complete".</summary>
    public string TriggerPoint { get; private set; } = default!;
    public string ConditionExpression { get; private set; } = default!;
    public RuleAction Action { get; private set; }
    /// <summary>Shown to the user (block, warning) or used as the nonconformance title or notification text.</summary>
    public string Message { get; private set; } = default!;
    /// <summary>The process code (StartProcess) or the role name (Notify).</summary>
    public string? ActionTarget { get; private set; }
    /// <summary>Severity of the nonconformance (CreateNonconformance).</summary>
    public DefectSeverity? Severity { get; private set; }
    /// <summary>Lower numbers are evaluated first.</summary>
    public int Priority { get; private set; }
    /// <summary>When set, the rule applies only in this plant.</summary>
    public Guid? PlantId { get; private set; }
    public RuleStatus Status { get; private set; }
    /// <summary>Counts every change of the rule definition.</summary>
    public int RevisionNumber { get; private set; }
    public string LastEditedBy { get; private set; } = default!;
    public string? ActivatedBy { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }

    public void Change(BusinessRuleData data, string actor)
    {
        Apply(data, actor);
        RevisionNumber++;
        // A changed rule must be checked again before it is evaluated.
        Status = RuleStatus.Draft;
        ActivatedBy = null;
        ActivatedAtUtc = null;
    }

    /// <summary>Activates the rule. The person who last changed it cannot activate it.</summary>
    public void Activate(DateTimeOffset now, string actor)
    {
        if (Status == RuleStatus.Active)
        {
            throw new DomainException($"Rule {Code} is already active.");
        }
        if (string.Equals(LastEditedBy, actor, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who last changed the rule cannot activate it.");
        }
        Status = RuleStatus.Active;
        ActivatedBy = actor;
        ActivatedAtUtc = now;
    }

    public void Deactivate()
    {
        if (Status != RuleStatus.Active)
        {
            throw new DomainException($"Rule {Code} is not active.");
        }
        Status = RuleStatus.Inactive;
    }

    private void Apply(BusinessRuleData data, string actor)
    {
        Name = Guard.Required(data.Name, "Name");
        Description = Guard.Optional(data.Description, "Description", 2000);
        TriggerPoint = Guard.Required(data.TriggerPoint, "Trigger point", 100).ToLowerInvariant();
        ConditionExpression = Guard.Required(data.ConditionExpression, "Condition", 2000);
        if (ExpressionParser.SyntaxError(ConditionExpression) is { } syntaxError)
        {
            throw new DomainException($"Condition: {syntaxError}");
        }
        Action = data.Action;
        Message = Guard.Required(data.Message, "Message", 500);
        ActionTarget = Guard.Optional(data.ActionTarget, "Action target", 100);
        if ((Action is RuleAction.StartProcess or RuleAction.Notify) && ActionTarget is null)
        {
            throw new DomainException(Action == RuleAction.StartProcess
                ? "A rule that starts a process needs the process code."
                : "A rule that notifies needs the role.");
        }
        if (Action == RuleAction.StartProcess)
        {
            ActionTarget = Guard.Code(ActionTarget, "Process code");
        }
        Severity = Action == RuleAction.CreateNonconformance ? data.Severity ?? DefectSeverity.Major : null;
        if (data.Priority is < 0 or > 10000)
        {
            throw new DomainException("The priority must be between 0 and 10000.");
        }
        Priority = data.Priority;
        PlantId = data.PlantId;
        LastEditedBy = Guard.Required(actor, "Edited by", 256);
    }
}

/// <summary>
/// A rule whose condition was true at a trigger point: what was checked, the facts, and what the rule did.
/// Written once. High volume: records older than the live retention period move to the historical database (ODS).
/// A blocking rule refuses the action, so its record is written separately from the refused action.
/// </summary>
public class RuleEvaluationRecord : Entity, ITenantScoped
{
    private RuleEvaluationRecord() { }

    public RuleEvaluationRecord(
        BusinessRule rule,
        string? entityType,
        string? entityReference,
        string message,
        string factsJson,
        string? result,
        DateTimeOffset evaluatedAtUtc,
        string actor)
    {
        BusinessRuleId = rule.Id;
        RuleCode = rule.Code;
        RuleRevision = rule.RevisionNumber;
        TriggerPoint = rule.TriggerPoint;
        Action = rule.Action;
        EntityType = Truncate(entityType, 100);
        EntityReference = Truncate(entityReference, 200);
        Message = Truncate(message, 1000)!;
        FactsJson = Truncate(factsJson, 8000)!;
        Result = Truncate(result, 500);
        EvaluatedAtUtc = evaluatedAtUtc;
        Actor = Truncate(actor, 256)!;
    }

    public Guid TenantId { get; set; }
    public Guid BusinessRuleId { get; private set; }
    public string RuleCode { get; private set; } = default!;
    public int RuleRevision { get; private set; }
    public string TriggerPoint { get; private set; } = default!;
    public RuleAction Action { get; private set; }
    public string? EntityType { get; private set; }
    /// <summary>What was checked, for example "PO-2026-00012 / 20".</summary>
    public string? EntityReference { get; private set; }
    public string Message { get; private set; } = default!;
    public string FactsJson { get; private set; } = default!;
    /// <summary>What the action produced, for example the nonconformance or process instance number.</summary>
    public string? Result { get; private set; }
    public DateTimeOffset EvaluatedAtUtc { get; private set; }
    public string Actor { get; private set; } = default!;

    private static string? Truncate(string? text, int maximumLength)
    {
        return text is { } value && value.Length > maximumLength ? value[..maximumLength] : text;
    }
}
