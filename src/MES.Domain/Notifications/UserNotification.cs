using MES.Domain.Common;

namespace MES.Domain.Notifications;

public enum NotificationSeverity
{
    Information = 1,
    Warning = 2,
    Critical = 3,
}

/// <summary>A message for one user (in-app inbox, optionally also sent by e-mail).</summary>
public class UserNotification : Entity, ITenantScoped
{
    private UserNotification() { }

    public UserNotification(
        Guid userId,
        string title,
        string message,
        NotificationSeverity severity,
        string? link,
        string sourceType,
        Guid? sourceId,
        DateTimeOffset createdAtUtc,
        bool emailRequested = false)
    {
        EmailRequested = emailRequested;
        UserId = userId;
        Title = Guard.Required(title, "Title", 200);
        Message = Guard.Required(message, "Message", 2000);
        Severity = severity;
        Link = Guard.Optional(link, "Link", 500);
        SourceType = Guard.Required(sourceType, "Source type", 50);
        SourceId = sourceId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public NotificationSeverity Severity { get; private set; }
    public string? Link { get; private set; }
    public string SourceType { get; private set; } = default!;
    public Guid? SourceId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    /// <summary>Also send this notification by e-mail (sent by the e-mail dispatcher, at most three attempts).</summary>
    public bool EmailRequested { get; private set; }
    public int EmailAttempts { get; private set; }
    public DateTimeOffset? EmailSentAtUtc { get; private set; }
    public string? EmailError { get; private set; }

    public void MarkRead(DateTimeOffset atUtc)
    {
        if (ReadAtUtc is null)
        {
            ReadAtUtc = atUtc;
        }
    }

    public const int MaximumEmailAttempts = 3;

    public bool IsWaitingForEmail => EmailRequested && EmailSentAtUtc is null && EmailAttempts < MaximumEmailAttempts;

    public void RecordEmail(bool sent, string? error, DateTimeOffset atUtc)
    {
        EmailAttempts = EmailAttempts + 1;
        if (sent)
        {
            EmailSentAtUtc = atUtc;
            EmailError = null;
            return;
        }
        if (error is not null && error.Length > 500)
        {
            error = error[..500];
        }
        EmailError = error;
    }
}
