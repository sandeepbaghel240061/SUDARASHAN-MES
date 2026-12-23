using MES.Application.Abstractions;
using MES.Domain.Common;
using MES.Domain.Notifications;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using MES.Notification;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.RuleEngine;

/// <summary>
/// Evaluates the active business rules of a trigger point. Rules are data, so they change without recompiling.
/// A matching Block rule refuses the action; the other actions (warning, nonconformance, process start,
/// notification) are carried out in the caller's unit of work. A rule whose condition cannot be evaluated (for
/// example it reads a fact that is missing in a way that breaks it) is recorded as a rule error and, for a blocking
/// rule, blocks too: a rule that cannot be checked must not let the action through silently.
/// </summary>
internal sealed class BusinessRuleGate(
    IApplicationDbContext dbContext,
    RuleFactsBuilder factsBuilder,
    INotificationService notificationService,
    IProcessLauncher processLauncher,
    IDeviationReporter deviationReporter,
    IClock clock,
    ICurrentUser currentUser) : IBusinessRuleGate
{
    private const string SystemActor = "system:rule-engine";

    public async Task<RuleGateResult> EvaluateAsync(RuleSubject subject, CancellationToken cancellationToken = default)
    {
        var matches = await MatchingRulesAsync(subject, cancellationToken);
        var blocks = new List<RuleOutcome>();
        var others = new List<RuleOutcome>();
        foreach (var match in matches)
        {
            var outcome = new RuleOutcome(match.Rule.Code, match.Rule.Name, match.Rule.Action.ToString(), match.Message, null);
            (match.Rule.Action == RuleAction.Block ? blocks : others).Add(outcome);
        }
        return new RuleGateResult(blocks, others);
    }

    public async Task<RuleGateResult> EnforceAsync(RuleSubject subject, CancellationToken cancellationToken = default)
    {
        var matches = await MatchingRulesAsync(subject, cancellationToken);
        if (matches.Count == 0)
        {
            return RuleGateResult.Nothing;
        }
        var actor = currentUser.UserName ?? SystemActor;
        var now = clock.UtcNow;
        var blockingMatches = matches.Where(match => match.Rule.Action == RuleAction.Block).ToList();
        if (blockingMatches.Count > 0)
        {
            // Nothing else is carried out. The refusal is saved at once, because the caller's action is refused
            // and its unit of work is not saved. Callers ask the rules before they change anything.
            foreach (var match in blockingMatches)
            {
                dbContext.RuleEvaluationRecords.Add(NewRecord(match, subject, "blocked", now, actor));
            }
            await dbContext.SaveChangesAsync(cancellationToken);
            var reasons = blockingMatches.Select(match => $"[{match.Rule.Code}] {match.Message}").ToList();
            throw new DomainException("Blocked by business rule: " + string.Join(" ", reasons));
        }

        var outcomes = new List<RuleOutcome>();
        foreach (var match in matches)
        {
            var result = await CarryOutAsync(match, subject, cancellationToken);
            dbContext.RuleEvaluationRecords.Add(NewRecord(match, subject, result, now, actor));
            outcomes.Add(new RuleOutcome(match.Rule.Code, match.Rule.Name, match.Rule.Action.ToString(), match.Message, result));
        }
        return new RuleGateResult([], outcomes);
    }

    private sealed record Match(BusinessRule Rule, string Message, string FactsJson, ExpressionScope Facts);

    private async Task<List<Match>> MatchingRulesAsync(RuleSubject subject, CancellationToken cancellationToken)
    {
        var rules = await dbContext.BusinessRules.AsNoTracking()
            .Where(rule => rule.Status == RuleStatus.Active
                && rule.TriggerPoint == subject.TriggerPoint
                && (rule.PlantId == null || rule.PlantId == subject.PlantId))
            .OrderBy(rule => rule.Priority)
            .ThenBy(rule => rule.Code)
            .ToListAsync(cancellationToken);
        if (rules.Count == 0)
        {
            return [];
        }
        var facts = await factsBuilder.BuildAsync(subject, clock.UtcNow, cancellationToken);
        var factsJson = ProcessVariables.ToJson(facts.Values.Where(pair => pair.Value is not null).ToDictionary(pair => pair.Key, pair => pair.Value));
        var matches = new List<Match>();
        foreach (var rule in rules)
        {
            bool isMatch;
            var message = rule.Message;
            try
            {
                isMatch = ExpressionValues.AsCondition(ExpressionEvaluator.Evaluate(rule.ConditionExpression, facts), rule.Code);
            }
            catch (DomainException exception)
            {
                // A rule that cannot be evaluated: a blocking rule blocks, others are only reported.
                isMatch = rule.Action == RuleAction.Block;
                message = $"{rule.Message} (the rule could not be evaluated: {exception.Message})";
            }
            if (isMatch)
            {
                matches.Add(new Match(rule, RenderMessage(message, facts), factsJson, facts));
            }
        }
        return matches;
    }

    /// <summary>Messages may contain {{expression}} parts, for example "Lot {{lot.number}} has expired".</summary>
    private static string RenderMessage(string message, ExpressionScope facts)
    {
        var rendered = message;
        var start = rendered.IndexOf("{{", StringComparison.Ordinal);
        while (start >= 0)
        {
            var end = rendered.IndexOf("}}", start, StringComparison.Ordinal);
            if (end < 0)
            {
                break;
            }
            var expression = rendered[(start + 2)..end];
            string value;
            try
            {
                value = ExpressionValues.AsText(ExpressionEvaluator.Evaluate(expression, facts));
            }
            catch (DomainException)
            {
                value = "?";
            }
            rendered = rendered[..start] + value + rendered[(end + 2)..];
            start = rendered.IndexOf("{{", start + value.Length, StringComparison.Ordinal);
        }
        return rendered;
    }

    private async Task<string?> CarryOutAsync(Match match, RuleSubject subject, CancellationToken cancellationToken)
    {
        var rule = match.Rule;
        switch (rule.Action)
        {
            case RuleAction.Warn:
                return "warning";
            case RuleAction.Notify:
                var recipients = await notificationService.NotifyRoleAsync(
                    new RoleNotification(
                        rule.ActionTarget!,
                        rule.Name,
                        match.Message,
                        NotificationSeverity.Warning,
                        null,
                        nameof(BusinessRule),
                        rule.Id,
                        false),
                    cancellationToken);
                return $"{recipients} user(s) notified";
            case RuleAction.CreateNonconformance:
                if (!deviationReporter.IsAvailable)
                {
                    return "the quality module is not installed";
                }
                var number = await deviationReporter.ReportAsync(
                    new DeviationReport(
                        match.Message,
                        $"Opened by rule {rule.Code} ({rule.Name}) at {subject.TriggerPoint}. {subject.EntityReference}",
                        rule.Severity ?? MES.Domain.Quality.DefectSeverity.Major,
                        subject.PlantId,
                        subject.MaterialId,
                        subject.MaterialLotId,
                        subject.ProductionOrderId,
                        subject.OrderOperationId,
                        null),
                    cancellationToken);
                return number is null ? "no nonconformance opened" : $"nonconformance {number}";
            case RuleAction.StartProcess:
                if (!processLauncher.IsAvailable)
                {
                    return "the workflow engine is not installed";
                }
                var inputs = match.Facts.Values.ToDictionary(pair => pair.Key, pair => pair.Value);
                try
                {
                    var instanceNumber = await processLauncher.LaunchAsync(
                        new ProcessLaunchRequest(rule.ActionTarget!, subject.EntityReference, subject.PlantId, inputs, match.Message),
                        cancellationToken);
                    return $"process instance {instanceNumber}";
                }
                catch (DomainException exception)
                {
                    // A process that cannot start must not stop the action the rule only observes.
                    return $"process not started: {exception.Message}";
                }
            default:
                return null;
        }
    }

    private static RuleEvaluationRecord NewRecord(Match match, RuleSubject subject, string? result, DateTimeOffset now, string actor)
    {
        return new RuleEvaluationRecord(
            match.Rule,
            subject.EntityType,
            subject.EntityReference,
            match.Message,
            match.FactsJson,
            result,
            now,
            actor);
    }
}
