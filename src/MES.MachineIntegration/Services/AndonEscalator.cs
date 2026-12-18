using MES.Domain.Machines;
using MES.Domain.Notifications;
using MES.Notification;
using Microsoft.EntityFrameworkCore;

namespace MES.MachineIntegration.Services;

/// <summary>Notifies the roles of the escalation levels that are due for an Andon call.</summary>
internal sealed class AndonEscalator(MachineData data, INotificationService notifications)
{
    public async Task<List<AndonEscalationRule>> ActiveRulesAsync(CancellationToken cancellationToken)
    {
        return await data.Db.AndonEscalationRules
            .AsNoTracking()
            .Where(andonEscalationRule => andonEscalationRule.IsActive)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Escalates the call to every due level (the caller saves). Returns the number of levels reached.</summary>
    public async Task<int> EscalateAsync(
        AndonCall call,
        IReadOnlyList<AndonEscalationRule> rules,
        string locationText,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var dueRules = AndonEscalationPolicy.DueRules(call, rules, nowUtc);
        foreach (var rule in dueRules)
        {
            NotificationSeverity severity;
            if (call.Category == AndonCategory.Safety || rule.Level >= 3)
            {
                severity = NotificationSeverity.Critical;
            }
            else
            {
                severity = NotificationSeverity.Warning;
            }
            string title;
            if (rule.Level == 1)
            {
                title = $"Andon {call.Number}: {call.Category} at {locationText}";
            }
            else
            {
                title = $"Andon {call.Number} escalated to level {rule.Level}: {call.Category} at {locationText}";
            }
            var minutesOpen = (int)Math.Floor((nowUtc - call.RaisedAtUtc).TotalMinutes);
            var message = $"{call.Message} (raised by {call.RaisedBy}, open {minutesOpen} min, not yet acknowledged).";
            await notifications.NotifyRoleAsync(
                new RoleNotification(
                    rule.RoleName,
                    title,
                    message,
                    severity,
                    "/andon/calls",
                    nameof(AndonCall),
                    call.Id,
                    rule.NotifyByEmail),
                cancellationToken);
            call.EscalateTo(rule.Level, nowUtc);
        }
        return dueRules.Count;
    }

    public async Task<string> LocationTextAsync(AndonCall call, CancellationToken cancellationToken)
    {
        if (call.MachineId is { } machineId)
        {
            var machineCode = await data.Db.Machines
                .AsNoTracking()
                .Where(machine => machine.Id == machineId)
                .Select(machine => machine.Code)
                .FirstOrDefaultAsync(cancellationToken);
            if (machineCode is not null)
            {
                return "machine " + machineCode;
            }
        }
        if (call.WorkCenterId is { } workCenterId)
        {
            var workCenterCode = await data.Db.WorkCenters
                .AsNoTracking()
                .Where(workCenter => workCenter.Id == workCenterId)
                .Select(workCenter => workCenter.Code)
                .FirstOrDefaultAsync(cancellationToken);
            if (workCenterCode is not null)
            {
                return "work center " + workCenterCode;
            }
        }
        if (call.ProductionLineId is { } lineId)
        {
            var lineCode = await data.Db.ProductionLines
                .AsNoTracking()
                .Where(productionLine => productionLine.Id == lineId)
                .Select(productionLine => productionLine.Code)
                .FirstOrDefaultAsync(cancellationToken);
            if (lineCode is not null)
            {
                return "line " + lineCode;
            }
        }
        var plantCode = await data.Db.Plants
            .AsNoTracking()
            .Where(plant => plant.Id == call.PlantId)
            .Select(plant => plant.Code)
            .FirstOrDefaultAsync(cancellationToken);
        return "plant " + (plantCode ?? "?");
    }
}
