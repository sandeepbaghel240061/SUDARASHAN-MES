using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Domain.ProcessEngine;
using MES.Domain.Quality;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment.Items;

/// <summary>
/// Transports business rules. A rule that was active where it was made becomes active here after deployment: the
/// person who deployed it counts as the second person who activates it, because the rule was changed by the
/// transport, not by them. A rule that was not active arrives as a draft. The plant of a rule is local and is kept.
/// </summary>
internal sealed class BusinessRuleItemHandler(IApplicationDbContext db) : IDeploymentItemHandler
{
    internal const string TransportEditorName = "system:gpm-transport";

    public DeploymentItemKind Kind => DeploymentItemKind.BusinessRule;

    private sealed record RuleContent(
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
        bool WasActive);

    private sealed record RulePreviousState(
        string Name,
        string? Description,
        string TriggerPoint,
        string ConditionExpression,
        RuleAction Action,
        string Message,
        string? ActionTarget,
        DefectSeverity? Severity,
        int Priority,
        RuleStatus Status);

    public async Task<IReadOnlyList<ItemSummaryDto>> SearchAsync(string? search, int maximumCount, CancellationToken cancellationToken)
    {
        var query = db.BusinessRules.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            query = query.Where(rule => EF.Functions.Like(rule.Code.ToUpper(), pattern, "\\")
                || EF.Functions.Like(rule.Name.ToUpper(), pattern, "\\"));
        }
        var rules = await query.OrderBy(rule => rule.Code).Take(maximumCount).ToListAsync(cancellationToken);
        return rules.Select(rule => new ItemSummaryDto(Kind, rule.Code, rule.Name, rule.Description)).ToList();
    }

    public async Task<string?> FindNameAsync(string code, CancellationToken cancellationToken)
    {
        return await db.BusinessRules.AsNoTracking()
            .Where(rule => rule.Code == code)
            .Select(rule => rule.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PackageItem?> ExportAsync(string code, CancellationToken cancellationToken)
    {
        var rule = await db.BusinessRules.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken);
        if (rule is null)
        {
            return null;
        }
        var content = ContentOf(rule);
        return new PackageItem(Kind, rule.Code, rule.Name, HashOf(content), ItemJson.Write(content));
    }

    public async Task<string?> CurrentHashAsync(string code, CancellationToken cancellationToken)
    {
        var rule = await db.BusinessRules.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken);
        return rule is null ? null : HashOf(ContentOf(rule));
    }

    public async Task<IReadOnlyList<ItemReference>> ReferencesAsync(string code, CancellationToken cancellationToken)
    {
        var rule = await db.BusinessRules.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken);
        if (rule is { Action: RuleAction.StartProcess, ActionTarget: { } processCode } && !string.IsNullOrWhiteSpace(processCode))
        {
            return [new ItemReference(DeploymentItemKind.ProcessDefinition, processCode.Trim().ToUpperInvariant())];
        }
        return [];
    }

    public async Task<IReadOnlyList<string>> DifferencesAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<RuleContent>(item.ContentJson);
        var rule = await db.BusinessRules.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == item.Code, cancellationToken);
        if (rule is null)
        {
            return ["The rule does not exist here."];
        }
        var differences = new List<string>();
        void Compare(string label, string? current, string? incomingValue)
        {
            if ((current ?? string.Empty) != (incomingValue ?? string.Empty))
            {
                differences.Add($"{label}: '{current}' becomes '{incomingValue}'.");
            }
        }
        Compare("Name", rule.Name, incoming.Name);
        Compare("Trigger point", rule.TriggerPoint, incoming.TriggerPoint);
        Compare("Condition", rule.ConditionExpression, incoming.ConditionExpression);
        Compare("Action", rule.Action.ToString(), incoming.Action.ToString());
        Compare("Message", rule.Message, incoming.Message);
        Compare("Action target", rule.ActionTarget, incoming.ActionTarget);
        Compare("Severity", rule.Severity?.ToString(), incoming.Severity?.ToString());
        Compare("Priority", rule.Priority.ToString(), incoming.Priority.ToString());
        return differences;
    }

    public Task<string?> CheckAsync(PackageItem item, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<RuleContent>(item.ContentJson);
        if (MES.Domain.ProcessEngine.Expressions.ExpressionParser.SyntaxError(incoming.ConditionExpression) is { } syntaxError)
        {
            return Task.FromResult<string?>($"Condition: {syntaxError}");
        }
        return Task.FromResult<string?>(null);
    }

    public async Task<ItemApplyResult> ApplyAsync(PackageItem item, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var incoming = ItemJson.Read<RuleContent>(item.ContentJson);
        var existing = await db.BusinessRules.FirstOrDefaultAsync(rule => rule.Code == item.Code, cancellationToken);
        if (existing is null)
        {
            var created = new BusinessRule(incoming.Code, DataOf(incoming, null), TransportEditorName);
            db.BusinessRules.Add(created);
            if (incoming.WasActive)
            {
                created.Activate(now, deployer);
            }
            return new ItemApplyResult(ItemOutcome.Created, incoming.WasActive ? "Created and active." : "Created as draft.", null);
        }
        var currentHash = HashOf(ContentOf(existing));
        var ruleContentSame = currentHash == item.ContentHash;
        var shouldBeActive = incoming.WasActive;
        var isActive = existing.Status == RuleStatus.Active;
        if (ruleContentSame && (isActive == shouldBeActive || !shouldBeActive))
        {
            return new ItemApplyResult(ItemOutcome.Unchanged, "Already the same.", null);
        }
        var previousState = new RulePreviousState(
            existing.Name,
            existing.Description,
            existing.TriggerPoint,
            existing.ConditionExpression,
            existing.Action,
            existing.Message,
            existing.ActionTarget,
            existing.Severity,
            existing.Priority,
            existing.Status);
        if (!ruleContentSame)
        {
            existing.Change(DataOf(incoming, existing.PlantId), TransportEditorName);
        }
        if (shouldBeActive && existing.Status != RuleStatus.Active)
        {
            existing.Activate(now, deployer);
        }
        return new ItemApplyResult(ItemOutcome.Updated, $"Changed to revision {existing.RevisionNumber}" + (shouldBeActive ? " and active." : " (draft)."), ItemJson.Write(previousState));
    }

    public async Task<string> RestoreAsync(string code, string? previousStateJson, string deployer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rule = await db.BusinessRules.FirstOrDefaultAsync(candidate => candidate.Code == code, cancellationToken)
            ?? throw new DomainException($"Rule {code} no longer exists here.");
        if (previousStateJson is null)
        {
            if (rule.Status == RuleStatus.Active)
            {
                rule.Deactivate();
            }
            return "The deployment had created this rule; it is switched off.";
        }
        var previous = ItemJson.Read<RulePreviousState>(previousStateJson);
        var restoredData = new BusinessRuleData(
            previous.Name,
            previous.Description,
            previous.TriggerPoint,
            previous.ConditionExpression,
            previous.Action,
            previous.Message,
            previous.ActionTarget,
            previous.Severity,
            previous.Priority,
            rule.PlantId);
        rule.Change(restoredData, TransportEditorName);
        if (previous.Status is RuleStatus.Active or RuleStatus.Inactive)
        {
            rule.Activate(now, deployer);
        }
        if (previous.Status == RuleStatus.Inactive)
        {
            rule.Deactivate();
        }
        return $"Restored to the earlier content ({previous.Status}).";
    }

    private static RuleContent ContentOf(BusinessRule rule)
    {
        return new RuleContent(
            rule.Code,
            rule.Name,
            rule.Description,
            rule.TriggerPoint,
            rule.ConditionExpression,
            rule.Action,
            rule.Message,
            rule.ActionTarget,
            rule.Severity,
            rule.Priority,
            rule.Status == RuleStatus.Active);
    }

    private static BusinessRuleData DataOf(RuleContent content, Guid? plantId)
    {
        return new BusinessRuleData(
            content.Name,
            content.Description,
            content.TriggerPoint,
            content.ConditionExpression,
            content.Action,
            content.Message,
            content.ActionTarget,
            content.Severity,
            content.Priority,
            plantId);
    }

    private static string HashOf(RuleContent content)
    {
        var hashedContent = new
        {
            content.Name,
            content.Description,
            content.TriggerPoint,
            content.ConditionExpression,
            content.Action,
            content.Message,
            content.ActionTarget,
            content.Severity,
            content.Priority,
        };
        return ItemHash.Of(ItemJson.Write(hashedContent));
    }
}
