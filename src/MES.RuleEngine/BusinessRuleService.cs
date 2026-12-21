using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.RuleEngine;

public interface IBusinessRuleService
{
    Task<IReadOnlyList<TriggerPointDto>> TriggerPointsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessRuleDto>> ListAsync(RuleFilter filter, CancellationToken cancellationToken = default);
    Task<BusinessRuleDto> GetAsync(string code, CancellationToken cancellationToken = default);
    Task<BusinessRuleDto> CreateAsync(RuleRequest request, CancellationToken cancellationToken = default);
    Task<BusinessRuleDto> UpdateAsync(string code, RuleRequest request, CancellationToken cancellationToken = default);
    Task<BusinessRuleDto> ActivateAsync(string code, CancellationToken cancellationToken = default);
    Task<BusinessRuleDto> DeactivateAsync(string code, CancellationToken cancellationToken = default);
    Task<RuleTestResultDto> TestAsync(RuleTestRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RuleEvaluationDto>> EvaluationsAsync(RuleEvaluationFilter filter, CancellationToken cancellationToken = default);
}

/// <summary>
/// Maintains business rules: create and change (a changed rule goes back to draft), activate and deactivate (the
/// person who last changed a rule cannot activate it), test a condition against sample facts, and read the log of
/// rules that matched (live and archived).
/// </summary>
internal sealed class BusinessRuleService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ICurrentUser currentUser,
    IProcessHistoryArchive archive) : IBusinessRuleService
{
    public async Task<IReadOnlyList<TriggerPointDto>> TriggerPointsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Read, cancellationToken);
        return RuleCatalog.TriggerPoints;
    }

    public async Task<IReadOnlyList<BusinessRuleDto>> ListAsync(RuleFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Read, cancellationToken);
        var query = dbContext.BusinessRules.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.TriggerPoint))
        {
            query = query.Where(rule => rule.TriggerPoint == filter.TriggerPoint);
        }
        if (filter.Status is { } status)
        {
            query = query.Where(rule => rule.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(rule => rule.Code.ToLower().Contains(search) || rule.Name.ToLower().Contains(search));
        }
        var rules = await query.OrderBy(rule => rule.TriggerPoint).ThenBy(rule => rule.Priority).ThenBy(rule => rule.Code)
            .Take(500).ToListAsync(cancellationToken);
        return rules.Select(ToDto).ToList();
    }

    public async Task<BusinessRuleDto> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Read, cancellationToken);
        return ToDto(await LoadAsync(code, tracking: false, cancellationToken));
    }

    public async Task<BusinessRuleDto> CreateAsync(RuleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Manage, cancellationToken);
        var code = Guard.Code(request.Code, "Rule code");
        if (await dbContext.BusinessRules.AnyAsync(rule => rule.Code == code, cancellationToken))
        {
            throw new ConflictException($"A rule with code {code} already exists.");
        }
        EnsureKnownTriggerPoint(request.TriggerPoint);
        await EnsureActionTargetExistsAsync(request, cancellationToken);
        var rule = new BusinessRule(code, ToData(request), guard.ActorName);
        dbContext.BusinessRules.Add(rule);
        audit.Record(AuditAction.BusinessEvent, nameof(BusinessRule), rule.Id.ToString(), $"Rule {code} created at {rule.TriggerPoint}: {rule.ConditionExpression}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(rule);
    }

    public async Task<BusinessRuleDto> UpdateAsync(string code, RuleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Manage, cancellationToken);
        var rule = await LoadAsync(code, tracking: true, cancellationToken);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(rule, version);
        }
        EnsureKnownTriggerPoint(request.TriggerPoint);
        await EnsureActionTargetExistsAsync(request, cancellationToken);
        rule.Change(ToData(request), guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(BusinessRule),
            rule.Id.ToString(),
            $"Rule {rule.Code} changed (revision {rule.RevisionNumber}), back to draft: {rule.ConditionExpression}");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(rule);
    }

    public async Task<BusinessRuleDto> ActivateAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Activate, cancellationToken);
        var rule = await LoadAsync(code, tracking: true, cancellationToken);
        rule.Activate(clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(BusinessRule), rule.Id.ToString(), $"Rule {rule.Code} (revision {rule.RevisionNumber}) activated");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(rule);
    }

    public async Task<BusinessRuleDto> DeactivateAsync(string code, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Activate, cancellationToken);
        var rule = await LoadAsync(code, tracking: true, cancellationToken);
        rule.Deactivate();
        audit.Record(AuditAction.BusinessEvent, nameof(BusinessRule), rule.Id.ToString(), $"Rule {rule.Code} deactivated");
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(rule);
    }

    public async Task<RuleTestResultDto> TestAsync(RuleTestRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Read, cancellationToken);
        try
        {
            var scope = new ExpressionScope(clock.UtcNow);
            foreach (var (name, text) in request.Facts ?? [])
            {
                scope.Set(name, ParseFact(text));
            }
            var result = ExpressionEvaluator.Evaluate(request.ConditionExpression, scope);
            return new RuleTestResultDto(true, ExpressionValues.AsCondition(result, "rule"), null);
        }
        catch (DomainException exception)
        {
            return new RuleTestResultDto(false, null, exception.Message);
        }
    }

    public async Task<IReadOnlyList<RuleEvaluationDto>> EvaluationsAsync(RuleEvaluationFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Rules.Read, cancellationToken);
        var take = filter.Take is > 0 and <= 500 ? filter.Take : 100;
        var query = dbContext.RuleEvaluationRecords.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.RuleCode))
        {
            var ruleCode = filter.RuleCode.Trim().ToUpperInvariant();
            query = query.Where(record => record.RuleCode == ruleCode);
        }
        if (!string.IsNullOrWhiteSpace(filter.TriggerPoint))
        {
            query = query.Where(record => record.TriggerPoint == filter.TriggerPoint);
        }
        if (filter.FromUtc is { } fromUtc)
        {
            query = query.Where(record => record.EvaluatedAtUtc >= fromUtc);
        }
        var live = await query.OrderByDescending(record => record.EvaluatedAtUtc).Take(take).ToListAsync(cancellationToken);
        var result = live
            .Select(record => new RuleEvaluationDto(
                record.Id, record.RuleCode, record.RuleRevision, record.TriggerPoint, record.Action, record.EntityType,
                record.EntityReference, record.Message, record.FactsJson, record.Result, record.EvaluatedAtUtc, record.Actor, false))
            .ToList();
        if (archive.IsConfigured && result.Count < take && currentUser.TenantId is { } tenantId)
        {
            var archived = await archive.RuleEvaluationsAsync(tenantId, filter.RuleCode?.Trim().ToUpperInvariant(), filter.FromUtc, take - result.Count, cancellationToken);
            result.AddRange(archived
                .Where(record => string.IsNullOrWhiteSpace(filter.TriggerPoint) || record.TriggerPoint == filter.TriggerPoint)
                .Select(record => new RuleEvaluationDto(
                    record.Id,
                    record.RuleCode,
                    record.RuleRevision,
                    record.TriggerPoint,
                    Enum.TryParse<RuleAction>(record.Action, out var action) ? action : RuleAction.Warn,
                    record.EntityType,
                    record.EntityReference,
                    record.Message,
                    record.FactsJson,
                    record.Result,
                    record.EvaluatedAtUtc,
                    record.Actor,
                    true)));
        }
        return result;
    }

    // ---- helpers --------------------------------------------------------------------------------

    private static object? ParseFact(string? text)
    {
        if (text is null)
        {
            return null;
        }
        if (ExpressionValues.TryNumber(text, out var number))
        {
            return number;
        }
        if (bool.TryParse(text, out var boolean))
        {
            return boolean;
        }
        return text;
    }

    private static void EnsureKnownTriggerPoint(string triggerPoint)
    {
        if (!RuleCatalog.IsKnownTriggerPoint((triggerPoint ?? string.Empty).Trim().ToLowerInvariant()))
        {
            throw new DomainException($"Unknown trigger point '{triggerPoint}'. Use one of: {string.Join(", ", RuleCatalog.TriggerPoints.Select(point => point.Code))}.");
        }
    }

    private async Task EnsureActionTargetExistsAsync(RuleRequest request, CancellationToken cancellationToken)
    {
        if (request.Action == RuleAction.StartProcess && !string.IsNullOrWhiteSpace(request.ActionTarget))
        {
            var processCode = request.ActionTarget.Trim().ToUpperInvariant();
            if (!await dbContext.ProcessDefinitions.AnyAsync(definition => definition.Code == processCode, cancellationToken))
            {
                throw new DomainException($"Process '{processCode}' does not exist.");
            }
        }
    }

    private static BusinessRuleData ToData(RuleRequest request)
    {
        return new BusinessRuleData(
            request.Name,
            request.Description,
            request.TriggerPoint,
            request.ConditionExpression,
            request.Action,
            request.Message,
            request.ActionTarget,
            request.Severity,
            request.Priority,
            request.PlantId);
    }

    private async Task<BusinessRule> LoadAsync(string code, bool tracking, CancellationToken cancellationToken)
    {
        var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
        var query = tracking ? dbContext.BusinessRules.AsQueryable() : dbContext.BusinessRules.AsNoTracking();
        return await query.FirstOrDefaultAsync(rule => rule.Code == normalized, cancellationToken)
            ?? throw new NotFoundException("Rule", code ?? string.Empty);
    }

    internal static BusinessRuleDto ToDto(BusinessRule rule)
    {
        return new BusinessRuleDto(
            rule.Id,
            rule.Version,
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
            rule.PlantId,
            rule.Status,
            rule.RevisionNumber,
            rule.LastEditedBy,
            rule.ActivatedBy,
            rule.ActivatedAtUtc);
    }
}
