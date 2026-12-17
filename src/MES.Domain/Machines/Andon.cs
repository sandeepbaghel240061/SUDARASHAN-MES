using MES.Domain.Common;

namespace MES.Domain.Machines;

/// <summary>Where an Andon call was raised.</summary>
public sealed record AndonLocation(Guid PlantId, Guid? ProductionLineId, Guid? WorkCenterId, Guid? MachineId);

/// <summary>
/// A call for help on the shop floor (Andon), raised by an operator or by a machine alarm. It is escalated level by
/// level to the roles in the escalation rules until someone acknowledges it, and closed when it is resolved.
/// </summary>
public class AndonCall : TenantEntity
{
    private AndonCall() { }

    public AndonCall(
        string number,
        AndonLocation location,
        AndonCategory category,
        AndonSource source,
        string message,
        string raisedBy,
        DateTimeOffset raisedAtUtc,
        Guid? machineAlarmId = null)
    {
        Number = Guard.Required(number, "Number", 30);
        PlantId = location.PlantId;
        ProductionLineId = location.ProductionLineId;
        WorkCenterId = location.WorkCenterId;
        MachineId = location.MachineId;
        Category = category;
        Source = source;
        Message = Guard.Required(message, "Message", 500);
        RaisedBy = Guard.Required(raisedBy, "Raised by", 256);
        RaisedAtUtc = raisedAtUtc;
        MachineAlarmId = machineAlarmId;
        Status = AndonStatus.Open;
    }

    public string Number { get; private set; } = default!;
    public Guid PlantId { get; private set; }
    public Guid? ProductionLineId { get; private set; }
    public Guid? WorkCenterId { get; private set; }
    public Guid? MachineId { get; private set; }
    public AndonCategory Category { get; private set; }
    public AndonSource Source { get; private set; }
    public Guid? MachineAlarmId { get; private set; }
    public string Message { get; private set; } = default!;
    public AndonStatus Status { get; private set; }
    public string RaisedBy { get; private set; } = default!;
    public DateTimeOffset RaisedAtUtc { get; private set; }
    /// <summary>0 until the first escalation rule has notified someone.</summary>
    public int EscalationLevel { get; private set; }
    public DateTimeOffset? LastEscalatedAtUtc { get; private set; }
    public string? AcknowledgedBy { get; private set; }
    public DateTimeOffset? AcknowledgedAtUtc { get; private set; }
    public string? ResolvedBy { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public string? Resolution { get; private set; }

    public bool IsOpen => Status != AndonStatus.Resolved;

    public void Acknowledge(string actor, DateTimeOffset atUtc)
    {
        if (Status != AndonStatus.Open)
        {
            throw new DomainException($"Andon call {Number} is {Status} and cannot be acknowledged.");
        }
        AcknowledgedBy = Guard.Required(actor, "Actor", 256);
        AcknowledgedAtUtc = atUtc;
        Status = AndonStatus.Acknowledged;
    }

    public void Resolve(string actor, string resolution, DateTimeOffset atUtc)
    {
        if (Status == AndonStatus.Resolved)
        {
            throw new DomainException($"Andon call {Number} is already resolved.");
        }
        if (AcknowledgedAtUtc is null)
        {
            AcknowledgedBy = Guard.Required(actor, "Actor", 256);
            AcknowledgedAtUtc = atUtc;
        }
        ResolvedBy = Guard.Required(actor, "Actor", 256);
        Resolution = Guard.Required(resolution, "Resolution", 1000);
        ResolvedAtUtc = atUtc;
        Status = AndonStatus.Resolved;
    }

    public void EscalateTo(int level, DateTimeOffset atUtc)
    {
        if (level <= EscalationLevel)
        {
            return;
        }
        EscalationLevel = level;
        LastEscalatedAtUtc = atUtc;
    }

    /// <summary>Minutes until the call was acknowledged (or until now if it is still open).</summary>
    public double ResponseMinutes(DateTimeOffset nowUtc)
    {
        var end = AcknowledgedAtUtc ?? nowUtc;
        return Math.Max(0, (end - RaisedAtUtc).TotalMinutes);
    }
}

/// <summary>
/// "If a call of this category is not acknowledged after N minutes, notify this role." Level 1 normally has 0
/// minutes, so the first responders are told at once. A rule without plant applies to all plants; a plant rule
/// replaces the general rule of the same category and level.
/// </summary>
public class AndonEscalationRule : TenantEntity
{
    private AndonEscalationRule() { }

    public AndonEscalationRule(
        Guid? plantId,
        AndonCategory category,
        int level,
        int afterMinutes,
        string roleName,
        bool notifyByEmail)
    {
        PlantId = plantId;
        Category = category;
        Update(level, afterMinutes, roleName, notifyByEmail);
    }

    public Guid? PlantId { get; private set; }
    public AndonCategory Category { get; private set; }
    public int Level { get; private set; }
    public int AfterMinutes { get; private set; }
    public string RoleName { get; private set; } = default!;
    public bool NotifyByEmail { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(int level, int afterMinutes, string roleName, bool notifyByEmail)
    {
        if (level < 1 || level > 9)
        {
            throw new DomainException("Escalation level must be between 1 and 9.");
        }
        if (afterMinutes < 0 || afterMinutes > 7 * 24 * 60)
        {
            throw new DomainException("Minutes must be between 0 and one week.");
        }
        Level = level;
        AfterMinutes = afterMinutes;
        RoleName = Guard.Required(roleName, "Role", 256);
        NotifyByEmail = notifyByEmail;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}

/// <summary>Decides which escalation levels of a call are due.</summary>
public static class AndonEscalationPolicy
{
    /// <summary>
    /// The rules that apply to a call: active rules of its category, plant-specific rules replacing general rules
    /// of the same level, ordered by level.
    /// </summary>
    public static IReadOnlyList<AndonEscalationRule> RulesFor(
        AndonCall call,
        IEnumerable<AndonEscalationRule> allRules)
    {
        var rulesByLevel = new SortedDictionary<int, AndonEscalationRule>();
        foreach (var rule in allRules)
        {
            if (!rule.IsActive || rule.Category != call.Category)
            {
                continue;
            }
            var isGeneralRule = rule.PlantId is null;
            var isRuleOfCallPlant = rule.PlantId == call.PlantId;
            if (!isGeneralRule && !isRuleOfCallPlant)
            {
                continue;
            }
            var levelAlreadyHasRule = rulesByLevel.TryGetValue(rule.Level, out var existingRule);
            if (!levelAlreadyHasRule)
            {
                rulesByLevel[rule.Level] = rule;
                continue;
            }
            // A plant-specific rule wins over the general rule of the same level.
            if (existingRule!.PlantId is null && isRuleOfCallPlant)
            {
                rulesByLevel[rule.Level] = rule;
            }
        }
        return rulesByLevel.Values.ToList();
    }

    /// <summary>
    /// Rules above the call's current level whose waiting time has passed. Calls that are acknowledged or resolved
    /// are not escalated further.
    /// </summary>
    public static IReadOnlyList<AndonEscalationRule> DueRules(
        AndonCall call,
        IEnumerable<AndonEscalationRule> allRules,
        DateTimeOffset nowUtc)
    {
        var dueRules = new List<AndonEscalationRule>();
        if (call.Status != AndonStatus.Open)
        {
            return dueRules;
        }
        var minutesOpen = (nowUtc - call.RaisedAtUtc).TotalMinutes;
        foreach (var rule in RulesFor(call, allRules))
        {
            var isAboveCurrentLevel = rule.Level > call.EscalationLevel;
            var waitingTimePassed = minutesOpen >= rule.AfterMinutes;
            if (isAboveCurrentLevel && waitingTimePassed)
            {
                dueRules.Add(rule);
            }
        }
        return dueRules;
    }
}
