using MES.Domain.Common;

namespace MES.Domain.ProcessEngine;

/// <summary>
/// A configurable manufacturing process designed in the Visual Process Builder, for example "Engine bolt
/// tightening", "Dispensing check" or "Line clearance approval". It has numbered versions: one draft at a time is
/// being designed, released versions are frozen and can run, and one released version is the active one that new
/// instances use. Rollback makes an older released version active again. A template is a process meant to be copied.
/// </summary>
public class ProcessDefinition : TenantEntity
{
    private readonly List<ProcessDefinitionVersion> versions = [];

    private ProcessDefinition() { }

    public ProcessDefinition(
        string code,
        string name,
        string? description,
        string? category,
        bool isTemplate,
        Guid? plantId,
        string initialGraphJson,
        string actor)
    {
        Code = Guard.Code(code, "Process code");
        Update(name, description, category, isTemplate, plantId);
        IsActive = true;
        versions.Add(new ProcessDefinitionVersion(Id, 1, initialGraphJson, "First version", actor));
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public string? Category { get; private set; }
    /// <summary>A reusable template: shown in the template gallery, normally copied rather than run.</summary>
    public bool IsTemplate { get; private set; }
    /// <summary>When set, the process is meant for one plant; otherwise for all plants.</summary>
    public Guid? PlantId { get; private set; }
    /// <summary>The released version new instances use; null until the first release.</summary>
    public int? ActiveVersionNumber { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyList<ProcessDefinitionVersion> Versions => versions;

    public ProcessDefinitionVersion? ActiveVersion => ActiveVersionNumber is { } activeNumber
        ? versions.FirstOrDefault(version => version.VersionNumber == activeNumber)
        : null;

    public ProcessDefinitionVersion? Draft => versions.FirstOrDefault(version => version.Status == ProcessVersionStatus.Draft);

    public void Update(string name, string? description, string? category, bool isTemplate, Guid? plantId)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description", 2000);
        Category = Guard.Optional(category, "Category", 100);
        IsTemplate = isTemplate;
        PlantId = plantId;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }

    public ProcessDefinitionVersion GetVersion(int versionNumber)
    {
        return versions.FirstOrDefault(version => version.VersionNumber == versionNumber)
            ?? throw new DomainException($"Process {Code} has no version {versionNumber}.");
    }

    /// <summary>Starts a new draft from a version (default: the newest). Only one draft can exist at a time.</summary>
    public ProcessDefinitionVersion CreateDraft(int? fromVersionNumber, string? changeNote, string actor)
    {
        if (Draft is not null)
        {
            throw new DomainException($"Process {Code} already has draft version {Draft.VersionNumber}.");
        }
        var source = fromVersionNumber is { } sourceNumber
            ? GetVersion(sourceNumber)
            : versions.OrderByDescending(version => version.VersionNumber).First();
        var nextNumber = versions.Max(version => version.VersionNumber) + 1;
        var draft = new ProcessDefinitionVersion(
            Id,
            nextNumber,
            source.GraphJson,
            changeNote ?? $"Copied from version {source.VersionNumber}",
            actor);
        versions.Add(draft);
        return draft;
    }

    /// <summary>
    /// Releases (deploys) the draft: it is frozen and becomes the active version. The person who last changed the
    /// design cannot release it (four-eyes principle). The caller validates the design first.
    /// </summary>
    public ProcessDefinitionVersion Release(int versionNumber, string? releaseNote, DateTimeOffset now, string actor)
    {
        var version = GetVersion(versionNumber);
        version.Release(releaseNote, now, actor);
        ActiveVersionNumber = version.VersionNumber;
        return version;
    }

    /// <summary>Makes an earlier released version the active one again (rollback of a deployment).</summary>
    public ProcessDefinitionVersion Rollback(int versionNumber, string reason)
    {
        Guard.Required(reason, "Reason", 500);
        var version = GetVersion(versionNumber);
        if (version.Status != ProcessVersionStatus.Released)
        {
            throw new DomainException($"Only a released version can be made active; version {versionNumber} is {version.Status}.");
        }
        if (ActiveVersionNumber == versionNumber)
        {
            throw new DomainException($"Version {versionNumber} is already active.");
        }
        ActiveVersionNumber = versionNumber;
        return version;
    }

    /// <summary>Retires a released version that is not active: it can no longer be started or made active.</summary>
    public void Retire(int versionNumber, DateTimeOffset now)
    {
        var version = GetVersion(versionNumber);
        if (ActiveVersionNumber == versionNumber)
        {
            throw new DomainException($"Version {versionNumber} is active; make another version active first.");
        }
        version.Retire(now);
    }

    /// <summary>Discards the draft (it was never released).</summary>
    public void DiscardDraft()
    {
        var draft = Draft ?? throw new DomainException($"Process {Code} has no draft.");
        if (versions.Count == 1)
        {
            throw new DomainException("The only version of a process cannot be discarded.");
        }
        versions.Remove(draft);
    }
}

/// <summary>One numbered version of a process design.</summary>
public class ProcessDefinitionVersion : Entity
{
    private ProcessDefinitionVersion() { }

    internal ProcessDefinitionVersion(Guid processDefinitionId, int versionNumber, string graphJson, string? changeNote, string actor)
    {
        ProcessDefinitionId = processDefinitionId;
        VersionNumber = versionNumber;
        Status = ProcessVersionStatus.Draft;
        GraphJson = graphJson;
        ChangeNote = Guard.Optional(changeNote, "Change note", 1000);
        LastEditedBy = actor;
    }

    public Guid ProcessDefinitionId { get; private set; }
    public int VersionNumber { get; private set; }
    public ProcessVersionStatus Status { get; private set; }
    /// <summary>The design (<see cref="ProcessGraph"/>) as JSON.</summary>
    public string GraphJson { get; private set; } = default!;
    public string? ChangeNote { get; private set; }
    public string LastEditedBy { get; private set; } = default!;
    public string? ReleasedBy { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }
    public string? ReleaseNote { get; private set; }
    public DateTimeOffset? RetiredAtUtc { get; private set; }

    public ProcessGraph Graph() => ProcessGraph.FromJson(GraphJson);

    public void ChangeDesign(string graphJson, string? changeNote, string actor)
    {
        if (Status != ProcessVersionStatus.Draft)
        {
            throw new DomainException($"Version {VersionNumber} is {Status} and cannot be changed; create a new draft.");
        }
        GraphJson = graphJson;
        if (changeNote is not null)
        {
            ChangeNote = Guard.Optional(changeNote, "Change note", 1000);
        }
        LastEditedBy = actor;
    }

    internal void Release(string? releaseNote, DateTimeOffset now, string actor)
    {
        if (Status != ProcessVersionStatus.Draft)
        {
            throw new DomainException($"Version {VersionNumber} is {Status}; only a draft can be released.");
        }
        if (string.Equals(LastEditedBy, actor, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who last changed the design cannot release it.");
        }
        Status = ProcessVersionStatus.Released;
        ReleasedBy = actor;
        ReleasedAtUtc = now;
        ReleaseNote = Guard.Optional(releaseNote, "Release note", 1000);
    }

    internal void Retire(DateTimeOffset now)
    {
        if (Status != ProcessVersionStatus.Released)
        {
            throw new DomainException($"Version {VersionNumber} is {Status}; only a released version can be retired.");
        }
        Status = ProcessVersionStatus.Retired;
        RetiredAtUtc = now;
    }
}

/// <summary>
/// Starts a process automatically: on a schedule (every N minutes, or every day at a time in UTC) or when a named
/// event is published (for example "andon.raised"), optionally only when a condition on the event data holds.
/// </summary>
public class ProcessTrigger : TenantEntity
{
    private ProcessTrigger() { }

    public ProcessTrigger(
        Guid processDefinitionId,
        ProcessTriggerKind kind,
        int? intervalMinutes,
        TimeOnly? dailyAtUtc,
        string? eventName,
        string? conditionExpression,
        string? inputJson,
        DateTimeOffset now)
    {
        ProcessDefinitionId = processDefinitionId;
        Kind = kind;
        IsActive = true;
        Change(intervalMinutes, dailyAtUtc, eventName, conditionExpression, inputJson, now);
    }

    public Guid ProcessDefinitionId { get; private set; }
    public ProcessTriggerKind Kind { get; private set; }
    public int? IntervalMinutes { get; private set; }
    public TimeOnly? DailyAtUtc { get; private set; }
    public string? EventName { get; private set; }
    /// <summary>For event triggers: only start when this expression is true over the event data (event.*).</summary>
    public string? ConditionExpression { get; private set; }
    /// <summary>Input variables given to every started instance, as a JSON object.</summary>
    public string? InputJson { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset? NextRunAtUtc { get; private set; }
    public DateTimeOffset? LastRunAtUtc { get; private set; }
    public string? LastResult { get; private set; }

    public void Change(
        int? intervalMinutes,
        TimeOnly? dailyAtUtc,
        string? eventName,
        string? conditionExpression,
        string? inputJson,
        DateTimeOffset now)
    {
        if (Kind == ProcessTriggerKind.Schedule)
        {
            if (intervalMinutes is null == dailyAtUtc is null)
            {
                throw new DomainException("A schedule needs either an interval in minutes or a daily time, not both.");
            }
            if (intervalMinutes is { } minutes && (minutes < 1 || minutes > 525600))
            {
                throw new DomainException("The interval must be between 1 minute and one year.");
            }
            IntervalMinutes = intervalMinutes;
            DailyAtUtc = dailyAtUtc;
            EventName = null;
            ConditionExpression = null;
            NextRunAtUtc = NextScheduledRun(now);
        }
        else
        {
            EventName = Guard.Required(eventName, "Event name", 100).ToLowerInvariant();
            ConditionExpression = Guard.Optional(conditionExpression, "Condition", 2000);
            if (ConditionExpression is not null && Expressions.ExpressionParser.SyntaxError(ConditionExpression) is { } syntaxError)
            {
                throw new DomainException($"Condition: {syntaxError}");
            }
            IntervalMinutes = null;
            DailyAtUtc = null;
            NextRunAtUtc = null;
        }
        if (!string.IsNullOrWhiteSpace(inputJson))
        {
            try
            {
                ProcessVariables.FromJson(inputJson);
            }
            catch (System.Text.Json.JsonException)
            {
                throw new DomainException("The input must be a JSON object, for example {\"line\": \"L1\"}.");
            }
        }
        InputJson = Guard.Optional(inputJson, "Input", 4000);
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        if (isActive && Kind == ProcessTriggerKind.Schedule)
        {
            NextRunAtUtc = NextScheduledRun(now);
        }
    }

    public bool IsDue(DateTimeOffset now) => IsActive && Kind == ProcessTriggerKind.Schedule && NextRunAtUtc <= now;

    public void RecordRun(DateTimeOffset now, string result)
    {
        LastRunAtUtc = now;
        LastResult = result.Length > 500 ? result[..500] : result;
        if (Kind == ProcessTriggerKind.Schedule)
        {
            NextRunAtUtc = NextScheduledRun(now);
        }
    }

    private DateTimeOffset NextScheduledRun(DateTimeOffset now)
    {
        if (IntervalMinutes is { } minutes)
        {
            return now.AddMinutes(minutes);
        }
        var todayAtTime = new DateTimeOffset(now.UtcDateTime.Date.Add(DailyAtUtc!.Value.ToTimeSpan()), TimeSpan.Zero);
        return todayAtTime > now ? todayAtTime : todayAtTime.AddDays(1);
    }
}
