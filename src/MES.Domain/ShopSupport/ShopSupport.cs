using MES.Domain.Common;

namespace MES.Domain.ShopSupport;

// ---- time and labor -------------------------------------------------------------------------------

/// <summary>What a person can clock on to besides an order: cleaning, training, waiting for material, and so on.</summary>
public class ActivityCode : TenantEntity
{
    private ActivityCode() { }

    public ActivityCode(string code, string name, bool isProductive)
    {
        Code = Guard.Code(code, "Activity code");
        Name = Guard.Required(name, "Name", 200);
        IsProductive = isProductive;
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    /// <summary>Productive time counts as direct labor; the rest is indirect time (waiting, training, cleaning).</summary>
    public bool IsProductive { get; private set; }
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
}

public enum AttendanceStatus
{
    Open = 1,
    Closed = 2,
    Approved = 3,
}

/// <summary>One stretch of presence of one person on one activity (or order). A person has at most one open stretch.</summary>
public class AttendanceRecord : TenantEntity
{
    private AttendanceRecord() { }

    public AttendanceRecord(string userName, Guid? plantId, Guid? activityCodeId, string? productionOrderNumber, DateTimeOffset clockInUtc)
    {
        UserName = Guard.Required(userName, "User", 256);
        PlantId = plantId;
        ActivityCodeId = activityCodeId;
        ProductionOrderNumber = Guard.Optional(productionOrderNumber, "Order number", 50);
        ClockInUtc = clockInUtc;
        Status = AttendanceStatus.Open;
    }

    public string UserName { get; private set; } = default!;
    public Guid? PlantId { get; private set; }
    public Guid? ActivityCodeId { get; private set; }
    public string? ProductionOrderNumber { get; private set; }
    public DateTimeOffset ClockInUtc { get; private set; }
    public DateTimeOffset? ClockOutUtc { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public string? ApprovedBy { get; private set; }
    public string? CorrectionReason { get; private set; }

    public decimal Minutes(DateTimeOffset now)
    {
        var end = ClockOutUtc ?? now;
        return end > ClockInUtc ? (decimal)(end - ClockInUtc).TotalMinutes : 0m;
    }

    public void ClockOut(DateTimeOffset now)
    {
        if (Status != AttendanceStatus.Open)
        {
            throw new DomainException("This attendance record is already closed.");
        }
        if (now < ClockInUtc)
        {
            throw new DomainException("The clock-out time cannot be before the clock-in time.");
        }
        ClockOutUtc = now;
        Status = AttendanceStatus.Closed;
    }

    /// <summary>A supervisor corrects the times of a closed record (a forgotten clock-out). The reason is kept.</summary>
    public void Correct(DateTimeOffset clockInUtc, DateTimeOffset clockOutUtc, string reason)
    {
        if (Status == AttendanceStatus.Approved)
        {
            throw new DomainException("An approved record cannot be corrected.");
        }
        if (clockOutUtc <= clockInUtc)
        {
            throw new DomainException("The clock-out time must be after the clock-in time.");
        }
        ClockInUtc = clockInUtc;
        ClockOutUtc = clockOutUtc;
        Status = AttendanceStatus.Closed;
        CorrectionReason = Guard.Required(reason, "Reason", 500);
    }

    public void Approve(string approver)
    {
        if (Status != AttendanceStatus.Closed)
        {
            throw new DomainException("Only a closed record can be approved.");
        }
        if (string.Equals(approver, UserName, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Nobody can approve their own working time.");
        }
        Status = AttendanceStatus.Approved;
        ApprovedBy = approver;
    }
}

// ---- label printing -------------------------------------------------------------------------------

public enum LabelLanguage
{
    Zpl = 1,
    Text = 2,
}

public enum LabelSubject
{
    Lot = 1,
    SerialNumber = 2,
    StorageLocation = 3,
    HandlingUnit = 4,
    Free = 5,
}

public class LabelPrinter : TenantEntity
{
    private LabelPrinter() { }

    public LabelPrinter(string code, string name, LabelLanguage language, string? host, int? port)
    {
        Code = Guard.Code(code, "Printer code");
        Name = Guard.Required(name, "Name", 200);
        Language = language;
        Host = Guard.Optional(host, "Host", 200);
        Port = port;
        if (Host is not null && (port is null or <= 0 or > 65535))
        {
            throw new DomainException("A printer with a host needs a port between 1 and 65535 (raw printing is usually 9100).");
        }
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public LabelLanguage Language { get; private set; }
    /// <summary>Network address for raw printing. Without it labels are only spooled (kept for download).</summary>
    public string? Host { get; private set; }
    public int? Port { get; private set; }
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
}

public class LabelTemplate : TenantEntity
{
    private LabelTemplate() { }

    public LabelTemplate(string code, string name, LabelSubject subject, LabelLanguage language, string body)
    {
        Code = Guard.Code(code, "Template code");
        Name = Guard.Required(name, "Name", 200);
        Subject = subject;
        Language = language;
        Body = Guard.Required(body, "Label body", 8000);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public LabelSubject Subject { get; private set; }
    public LabelLanguage Language { get; private set; }
    /// <summary>Label text with fields in double curly braces, for example {{LotNumber}}.</summary>
    public string Body { get; private set; } = default!;
    public bool IsActive { get; private set; }

    public void ChangeBody(string body)
    {
        Body = Guard.Required(body, "Label body", 8000);
    }

    public void Deactivate() => IsActive = false;
}

public enum LabelJobStatus
{
    Spooled = 1,
    Sent = 2,
    Failed = 3,
}

public class LabelPrintJob : TenantEntity
{
    private LabelPrintJob() { }

    public LabelPrintJob(Guid templateId, Guid printerId, string subjectKey, string content, int copies, string requestedBy)
    {
        TemplateId = templateId;
        PrinterId = printerId;
        SubjectKey = Guard.Required(subjectKey, "Subject", 200);
        Content = content;
        Copies = copies < 1 ? 1 : copies;
        RequestedBy = Guard.Required(requestedBy, "User", 256);
        Status = LabelJobStatus.Spooled;
    }

    public Guid TemplateId { get; private set; }
    public Guid PrinterId { get; private set; }
    public string SubjectKey { get; private set; } = default!;
    public string Content { get; private set; } = default!;
    public int Copies { get; private set; }
    public string RequestedBy { get; private set; } = default!;
    public LabelJobStatus Status { get; private set; }
    public string? Error { get; private set; }

    public void MarkSent() => Status = LabelJobStatus.Sent;

    public void MarkFailed(string error)
    {
        Status = LabelJobStatus.Failed;
        Error = Guard.Optional(error, "Error", 500);
    }
}

// ---- issue management -----------------------------------------------------------------------------

public enum IssueCategory
{
    Quality = 1,
    Equipment = 2,
    Material = 3,
    Safety = 4,
    Process = 5,
    Other = 6,
}

public enum IssueSeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}

public enum IssueStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,
}

/// <summary>A problem reported on the shop floor, followed until it is solved: owner, due date, comments, escalation.</summary>
public class ShopIssue : TenantEntity
{
    private ShopIssue() { }

    public ShopIssue(
        string number,
        string title,
        string? description,
        IssueCategory category,
        IssueSeverity severity,
        string reportedBy,
        Guid? plantId,
        string? productionOrderNumber,
        string? equipmentCode,
        DateTimeOffset reportedAtUtc,
        DateTimeOffset dueUtc)
    {
        Number = Guard.Code(number, "Issue number");
        Title = Guard.Required(title, "Title", 200);
        Description = Guard.Optional(description, "Description", 2000);
        Category = category;
        Severity = severity;
        ReportedBy = Guard.Required(reportedBy, "Reporter", 256);
        PlantId = plantId;
        ProductionOrderNumber = Guard.Optional(productionOrderNumber, "Order number", 50);
        EquipmentCode = Guard.Optional(equipmentCode, "Equipment code", 50);
        ReportedAtUtc = reportedAtUtc;
        DueUtc = dueUtc;
        Status = IssueStatus.Open;
    }

    public string Number { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public IssueCategory Category { get; private set; }
    public IssueSeverity Severity { get; private set; }
    public IssueStatus Status { get; private set; }
    public string ReportedBy { get; private set; } = default!;
    public string? AssignedTo { get; private set; }
    public Guid? PlantId { get; private set; }
    public string? ProductionOrderNumber { get; private set; }
    public string? EquipmentCode { get; private set; }
    public DateTimeOffset ReportedAtUtc { get; private set; }
    public DateTimeOffset DueUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public string? Resolution { get; private set; }
    /// <summary>0 = not escalated. Each escalation raises the level by one; the level shows who has to look at it.</summary>
    public int EscalationLevel { get; private set; }

    public bool IsOpenWork => Status is IssueStatus.Open or IssueStatus.InProgress;

    public bool IsOverdue(DateTimeOffset now) => IsOpenWork && now > DueUtc;

    /// <summary>Hours allowed before an issue of this severity is due.</summary>
    public static int DueHours(IssueSeverity severity) => severity switch
    {
        IssueSeverity.Critical => 4,
        IssueSeverity.High => 24,
        IssueSeverity.Medium => 72,
        _ => 168,
    };

    public void Assign(string assignee)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Issue {Number} is {Status.ToString().ToLowerInvariant()}.");
        }
        AssignedTo = Guard.Required(assignee, "Assignee", 256);
        Status = IssueStatus.InProgress;
    }

    public void Resolve(string resolution, DateTimeOffset now)
    {
        if (!IsOpenWork)
        {
            throw new DomainException($"Issue {Number} is {Status.ToString().ToLowerInvariant()}.");
        }
        Resolution = Guard.Required(resolution, "Resolution", 2000);
        ResolvedAtUtc = now;
        Status = IssueStatus.Resolved;
    }

    /// <summary>The reporter (or a manager) confirms the solution. The person who resolved it does not close it.</summary>
    public void Close(string closedBy, string? resolvedBy)
    {
        if (Status != IssueStatus.Resolved)
        {
            throw new DomainException("Only a resolved issue can be closed.");
        }
        if (resolvedBy is not null && string.Equals(closedBy, resolvedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who resolved the issue cannot also close it.");
        }
        Status = IssueStatus.Closed;
    }

    public void Reopen(DateTimeOffset now)
    {
        if (Status is not (IssueStatus.Resolved or IssueStatus.Closed))
        {
            throw new DomainException("Only a resolved or closed issue can be reopened.");
        }
        Status = IssueStatus.InProgress;
        ResolvedAtUtc = null;
        DueUtc = now.AddHours(DueHours(Severity));
    }

    public bool Escalate()
    {
        if (!IsOpenWork || EscalationLevel >= 3)
        {
            return false;
        }
        EscalationLevel += 1;
        return true;
    }

    public void ExtendDue(DateTimeOffset newDueUtc)
    {
        if (newDueUtc <= DueUtc)
        {
            throw new DomainException("The new due date must be later than the current one.");
        }
        DueUtc = newDueUtc;
    }
}

public class IssueComment : TenantEntity
{
    private IssueComment() { }

    public IssueComment(Guid issueId, string author, string text, DateTimeOffset atUtc)
    {
        IssueId = issueId;
        Author = Guard.Required(author, "Author", 256);
        Text = Guard.Required(text, "Comment", 2000);
        AtUtc = atUtc;
    }

    public Guid IssueId { get; private set; }
    public string Author { get; private set; } = default!;
    public string Text { get; private set; } = default!;
    public DateTimeOffset AtUtc { get; private set; }
}
