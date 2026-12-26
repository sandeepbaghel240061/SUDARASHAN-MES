using System.Net;
using System.Net.Mail;
using MES.Application.Abstractions;
using MES.Domain.Notifications;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Notification;

/// <summary>SMTP settings (section Notification:Smtp). E-mail is off while Host is empty.</summary>
public sealed class SmtpOptions
{
    public const string Section = "Notification:Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? UserName { get; set; }
    /// <summary>Set through an environment variable or secret store, never in a checked-in file.</summary>
    public string? Password { get; set; }
    public string From { get; set; } = "mes@localhost";
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}

/// <summary>A file sent with an e-mail.</summary>
public sealed record EmailAttachment(string FileName, byte[] Content, string ContentType);

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);

    /// <summary>Sends an e-mail with files attached (for example a report as CSV).</summary>
    Task SendAsync(string to, string subject, string body, IReadOnlyList<EmailAttachment> attachments, CancellationToken cancellationToken = default);
}

internal sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public bool IsConfigured => options.Value.IsConfigured;

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
        => SendAsync(to, subject, body, [], cancellationToken);

    public async Task SendAsync(string to, string subject, string body, IReadOnlyList<EmailAttachment> attachments, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            throw new InvalidOperationException("E-mail is not configured (Notification:Smtp:Host is empty).");
        }
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            Timeout = settings.TimeoutSeconds * 1000,
        };
        if (!string.IsNullOrWhiteSpace(settings.UserName))
        {
            client.Credentials = new NetworkCredential(settings.UserName, settings.Password);
        }
        using var message = new MailMessage(settings.From, to, subject, body);
        foreach (var attachment in attachments)
        {
            var stream = new MemoryStream(attachment.Content);
            message.Attachments.Add(new Attachment(stream, attachment.FileName, attachment.ContentType));
        }
        await client.SendMailAsync(message, cancellationToken);
    }
}

public interface IEmailDispatcher
{
    /// <summary>Sends waiting e-mail notifications of the current tenant. Returns the number sent.</summary>
    Task<int> DispatchAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Outbox dispatcher: notifications are saved first with "e-mail requested", then sent here, so a failing mail
/// server never blocks or rolls back the business action that caused the notification.
/// </summary>
internal sealed class EmailDispatcher(
    IApplicationDbContext dbContext,
    IUserDirectoryEmails userEmails,
    IEmailSender emailSender,
    IClock clock,
    ILogger<EmailDispatcher> logger) : IEmailDispatcher
{
    public async Task<int> DispatchAsync(CancellationToken cancellationToken = default)
    {
        if (!emailSender.IsConfigured)
        {
            return 0;
        }
        var waitingNotifications = await dbContext.Notifications
            .Where(notification => notification.EmailRequested
                && notification.EmailSentAtUtc == null
                && notification.EmailAttempts < UserNotification.MaximumEmailAttempts)
            .OrderBy(notification => notification.CreatedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        if (waitingNotifications.Count == 0)
        {
            return 0;
        }
        var userIds = waitingNotifications.Select(notification => notification.UserId).Distinct().ToList();
        var emailByUser = await userEmails.EmailsAsync(userIds, cancellationToken);
        var sentCount = 0;
        foreach (var notification in waitingNotifications)
        {
            var hasEmail = emailByUser.TryGetValue(notification.UserId, out var emailAddress)
                && !string.IsNullOrWhiteSpace(emailAddress);
            if (!hasEmail)
            {
                notification.RecordEmail(false, "The user has no e-mail address.", clock.UtcNow);
                continue;
            }
            try
            {
                await emailSender.SendAsync(
                    emailAddress!,
                    "[SUDARASHAN-MES] " + notification.Title,
                    notification.Message,
                    cancellationToken);
                notification.RecordEmail(true, null, clock.UtcNow);
                sentCount = sentCount + 1;
            }
            catch (Exception exception) when (exception is SmtpException or InvalidOperationException or IOException)
            {
                logger.LogWarning(exception, "E-mail for notification {NotificationId} failed", notification.Id);
                notification.RecordEmail(false, exception.Message, clock.UtcNow);
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return sentCount;
    }
}

/// <summary>E-mail addresses of users (implemented over the identity store).</summary>
public interface IUserDirectoryEmails
{
    Task<IReadOnlyDictionary<Guid, string?>> EmailsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}
