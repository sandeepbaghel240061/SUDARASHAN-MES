using MES.Domain.Common;

namespace MES.Domain.Automotive;

/// <summary>
/// The risk rules of an FMEA. Severity, occurrence and detection are rated 1 (best) to 10 (worst).
/// <para>
/// The risk priority number (RPN) is severity × occurrence × detection. The action priority is a plant rule that
/// looks at the severity first, because a rare but dangerous failure matters more than its product suggests. It is
/// NOT the official AIAG-VDA action priority table; a plant that must use that table replaces
/// <see cref="PriorityOf"/>.
/// </para>
/// </summary>
public static class FmeaRisk
{
    public const int HighRpn = 200;
    public const int MediumRpn = 100;

    public static int RpnOf(int severity, int occurrence, int detection)
    {
        return severity * occurrence * detection;
    }

    public static ActionPriority PriorityOf(int severity, int occurrence, int detection)
    {
        var riskPriorityNumber = RpnOf(severity, occurrence, detection);

        // Safety or regulatory failures (severity 9 or 10) need action unless they are very unlikely and easy to detect.
        if (severity >= 9)
        {
            return occurrence * detection >= 12 ? ActionPriority.High : ActionPriority.Medium;
        }
        if (riskPriorityNumber >= HighRpn)
        {
            return ActionPriority.High;
        }
        if (riskPriorityNumber >= MediumRpn)
        {
            return ActionPriority.Medium;
        }
        return ActionPriority.Low;
    }

    public static int Rating(int value, string field)
    {
        if (value is < 1 or > 10)
        {
            throw new DomainException($"{field} must be a rating from 1 to 10.");
        }
        return value;
    }
}

/// <summary>The values of one FMEA line.</summary>
public sealed record FmeaLineData(
    string ItemOrStep,
    string? FunctionOrRequirement,
    string FailureMode,
    string? Effect,
    string? Cause,
    int Severity,
    int Occurrence,
    int Detection,
    string? PreventionControl,
    string? DetectionControl,
    string? SpecialCharacteristic);

/// <summary>
/// A failure mode and cause with its ratings, the controls in place and the actions taken. After actions are
/// taken the line is rated again, so the remaining risk can be compared with the starting risk.
/// </summary>
public class FmeaLine : Entity
{
    private FmeaLine() { }

    internal FmeaLine(Guid fmeaStudyId, int lineNumber, FmeaLineData data)
    {
        FmeaStudyId = fmeaStudyId;
        LineNumber = lineNumber;
        Apply(data);
    }

    public Guid FmeaStudyId { get; private set; }
    public int LineNumber { get; private set; }

    /// <summary>The component or function (design FMEA) or the process step (process FMEA).</summary>
    public string ItemOrStep { get; private set; } = default!;
    public string? FunctionOrRequirement { get; private set; }
    public string FailureMode { get; private set; } = default!;
    public string? Effect { get; private set; }
    public string? Cause { get; private set; }
    public int Severity { get; private set; }
    public int Occurrence { get; private set; }
    public int Detection { get; private set; }
    public string? PreventionControl { get; private set; }
    public string? DetectionControl { get; private set; }

    /// <summary>Customer symbol for a critical or significant characteristic (for example CC or SC).</summary>
    public string? SpecialCharacteristic { get; private set; }

    public string? RecommendedAction { get; private set; }
    public string? Responsible { get; private set; }
    public DateOnly? TargetDate { get; private set; }

    public string? ActionTaken { get; private set; }
    public DateOnly? ActionCompletedOn { get; private set; }
    public int? NewSeverity { get; private set; }
    public int? NewOccurrence { get; private set; }
    public int? NewDetection { get; private set; }

    public int Rpn => FmeaRisk.RpnOf(Severity, Occurrence, Detection);
    public ActionPriority Priority => FmeaRisk.PriorityOf(Severity, Occurrence, Detection);
    public bool HasCompletedAction => ActionCompletedOn is not null;

    /// <summary>The ratings after the action, or the starting ratings while no action is completed.</summary>
    public int RemainingRpn => HasCompletedAction
        ? FmeaRisk.RpnOf(NewSeverity ?? Severity, NewOccurrence ?? Occurrence, NewDetection ?? Detection)
        : Rpn;

    public ActionPriority RemainingPriority => HasCompletedAction
        ? FmeaRisk.PriorityOf(NewSeverity ?? Severity, NewOccurrence ?? Occurrence, NewDetection ?? Detection)
        : Priority;

    internal void Apply(FmeaLineData data)
    {
        ItemOrStep = Guard.Required(data.ItemOrStep, "Item or step");
        FunctionOrRequirement = Guard.Optional(data.FunctionOrRequirement, "Function", 500);
        FailureMode = Guard.Required(data.FailureMode, "Failure mode", 500);
        Effect = Guard.Optional(data.Effect, "Effect", 500);
        Cause = Guard.Optional(data.Cause, "Cause", 500);
        Severity = FmeaRisk.Rating(data.Severity, "Severity");
        Occurrence = FmeaRisk.Rating(data.Occurrence, "Occurrence");
        Detection = FmeaRisk.Rating(data.Detection, "Detection");
        PreventionControl = Guard.Optional(data.PreventionControl, "Prevention control", 500);
        DetectionControl = Guard.Optional(data.DetectionControl, "Detection control", 500);
        SpecialCharacteristic = Guard.Optional(data.SpecialCharacteristic, "Special characteristic", 20);
    }

    internal void Plan(string? recommendedAction, string? responsible, DateOnly? targetDate)
    {
        RecommendedAction = Guard.Optional(recommendedAction, "Recommended action", 500);
        Responsible = Guard.Optional(responsible, "Responsible", 200);
        TargetDate = targetDate;
    }

    internal void CompleteAction(
        string actionTaken,
        DateOnly completedOn,
        int newSeverity,
        int newOccurrence,
        int newDetection)
    {
        ActionTaken = Guard.Required(actionTaken, "Action taken", 500);
        ActionCompletedOn = completedOn;
        NewSeverity = FmeaRisk.Rating(newSeverity, "New severity");
        NewOccurrence = FmeaRisk.Rating(newOccurrence, "New occurrence");
        NewDetection = FmeaRisk.Rating(newDetection, "New detection");
    }
}

/// <summary>
/// A failure mode and effects analysis (design or process) for one product. Status: Draft → Released → Obsolete.
/// A study can be released only when every high-priority line has an action planned or completed; after release
/// the rated lines are frozen, but actions can still be planned and completed (that is the purpose of an FMEA).
/// </summary>
public class FmeaStudy : TenantEntity
{
    private readonly List<FmeaLine> _lines = [];

    private FmeaStudy() { }

    public FmeaStudy(string code, string name, FmeaType type, Guid? productId, string? team, string? description)
    {
        Code = Guard.Code(code, "FMEA number");
        Type = type;
        ProductId = productId;
        Status = FmeaStatus.Draft;
        Revision = 1;
        UpdateHeader(name, team, description);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public FmeaType Type { get; private set; }
    public Guid? ProductId { get; private set; }
    public int Revision { get; private set; }
    public FmeaStatus Status { get; private set; }
    public string? Team { get; private set; }
    public string? Description { get; private set; }
    public string? ReleasedBy { get; private set; }
    public DateTimeOffset? ReleasedAtUtc { get; private set; }

    public IReadOnlyList<FmeaLine> Lines => _lines;

    public void UpdateHeader(string name, string? team, string? description)
    {
        EnsureNotObsolete();
        Name = Guard.Required(name, "Name");
        Team = Guard.Optional(team, "Team", 500);
        Description = Guard.Optional(description, "Description", 1000);
    }

    public FmeaLine AddLine(FmeaLineData data)
    {
        EnsureDraft();
        var lineNumber = _lines.Count == 0 ? 1 : _lines.Max(line => line.LineNumber) + 1;
        var line = new FmeaLine(Id, lineNumber, data);
        _lines.Add(line);
        return line;
    }

    public void UpdateLine(Guid lineId, FmeaLineData data)
    {
        EnsureDraft();
        FindLine(lineId).Apply(data);
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();
        _lines.Remove(FindLine(lineId));
    }

    /// <summary>Plans the action against a risk. Allowed while the study is a draft or released.</summary>
    public void PlanAction(Guid lineId, string? recommendedAction, string? responsible, DateOnly? targetDate)
    {
        EnsureNotObsolete();
        FindLine(lineId).Plan(recommendedAction, responsible, targetDate);
    }

    /// <summary>Records the action that was taken and the new ratings. The result can never be worse than before.</summary>
    public void CompleteAction(
        Guid lineId,
        string actionTaken,
        DateOnly completedOn,
        int newSeverity,
        int newOccurrence,
        int newDetection)
    {
        EnsureNotObsolete();
        var line = FindLine(lineId);
        if (string.IsNullOrWhiteSpace(line.RecommendedAction))
        {
            throw new DomainException("Plan the action before it is completed.");
        }
        if (newSeverity > line.Severity || newOccurrence > line.Occurrence || newDetection > line.Detection)
        {
            throw new DomainException(
                "After an action the ratings can stay the same or improve; they cannot be higher than the starting ratings.");
        }
        line.CompleteAction(actionTaken, completedOn, newSeverity, newOccurrence, newDetection);
    }

    public void Release(DateTimeOffset now, string actor)
    {
        EnsureDraft();
        if (_lines.Count == 0)
        {
            throw new DomainException("An FMEA without lines cannot be released.");
        }
        var unaddressed = _lines
            .Where(line => line.Priority == ActionPriority.High)
            .Where(line => string.IsNullOrWhiteSpace(line.RecommendedAction) && !line.HasCompletedAction)
            .Select(line => line.LineNumber)
            .ToList();
        if (unaddressed.Count > 0)
        {
            throw new DomainException(
                $"High-priority lines need an action before release: {string.Join(", ", unaddressed)}.");
        }
        Status = FmeaStatus.Released;
        ReleasedBy = Guard.Required(actor, "Releasing user", 256);
        ReleasedAtUtc = now;
    }

    public void MakeObsolete()
    {
        if (Status != FmeaStatus.Released)
        {
            throw new DomainException("Only a released FMEA can be made obsolete.");
        }
        Status = FmeaStatus.Obsolete;
    }

    private FmeaLine FindLine(Guid lineId)
    {
        return _lines.FirstOrDefault(line => line.Id == lineId)
            ?? throw new DomainException("The FMEA line does not exist.");
    }

    private void EnsureDraft()
    {
        if (Status != FmeaStatus.Draft)
        {
            throw new DomainException($"FMEA {Code} is {Status}; its lines can no longer be changed.");
        }
    }

    private void EnsureNotObsolete()
    {
        if (Status == FmeaStatus.Obsolete)
        {
            throw new DomainException($"FMEA {Code} is obsolete and cannot be changed.");
        }
    }
}
