using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Notifications;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Notification;

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Message,
    NotificationSeverity Severity,
    string? Link,
    string SourceType,
    Guid? SourceId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ReadAtUtc);

/// <summary>A message for the users of a role.</summary>
public sealed record RoleNotification(
    string RoleName,
    string Title,
    string Message,
    NotificationSeverity Severity,
    string? Link,
    string SourceType,
    Guid? SourceId,
    bool SendEmail);

public interface INotificationService
{
    /// <summary>
    /// Adds one notification per active user of the role to the current unit of work (saved by the caller).
    /// Returns the number of recipients.
    /// </summary>
    Task<int> NotifyRoleAsync(RoleNotification notification, CancellationToken cancellationToken = default);

    /// <summary>Notifications of the signed-in user, newest first.</summary>
    Task<IReadOnlyList<NotificationDto>> MineAsync(
        bool unreadOnly,
        int take,
        CancellationToken cancellationToken = default);

    Task<int> UnreadCountAsync(CancellationToken cancellationToken = default);
    Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task<int> MarkAllReadAsync(CancellationToken cancellationToken = default);
}

internal sealed class NotificationService(
    IApplicationDbContext dbContext,
    IUserDirectory userDirectory,
    ICurrentUser currentUser,
    IClock clock) : INotificationService
{
    public async Task<int> NotifyRoleAsync(RoleNotification notification, CancellationToken cancellationToken = default)
    {
        var recipients = await userDirectory.ActiveUsersInRoleAsync(notification.RoleName, cancellationToken);
        var now = clock.UtcNow;
        foreach (var recipient in recipients)
        {
            var wantsEmail = notification.SendEmail && !string.IsNullOrWhiteSpace(recipient.Email);
            dbContext.Notifications.Add(new UserNotification(
                recipient.UserId,
                notification.Title,
                notification.Message,
                notification.Severity,
                notification.Link,
                notification.SourceType,
                notification.SourceId,
                now,
                wantsEmail));
        }
        return recipients.Count;
    }

    public async Task<IReadOnlyList<NotificationDto>> MineAsync(
        bool unreadOnly,
        int take,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var boundedTake = Math.Clamp(take, 1, 200);
        var query = dbContext.Notifications.AsNoTracking().Where(notification => notification.UserId == userId);
        if (unreadOnly)
        {
            query = query.Where(notification => notification.ReadAtUtc == null);
        }
        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Take(boundedTake)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Title,
                notification.Message,
                notification.Severity,
                notification.Link,
                notification.SourceType,
                notification.SourceId,
                notification.CreatedAtUtc,
                notification.ReadAtUtc))
            .ToListAsync(cancellationToken);
        return notifications;
    }

    public async Task<int> UnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var unreadCount = await dbContext.Notifications.CountAsync(
            notification => notification.UserId == userId && notification.ReadAtUtc == null,
            cancellationToken);
        return unreadCount;
    }

    public async Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var notification = await dbContext.Notifications.FirstOrDefaultAsync(
            existingNotification => existingNotification.Id == notificationId && existingNotification.UserId == userId,
            cancellationToken);
        if (notification is null)
        {
            throw new NotFoundException("Notification", notificationId);
        }
        notification.MarkRead(clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var unreadNotifications = await dbContext.Notifications
            .Where(notification => notification.UserId == userId && notification.ReadAtUtc == null)
            .ToListAsync(cancellationToken);
        var now = clock.UtcNow;
        foreach (var notification in unreadNotifications)
        {
            notification.MarkRead(now);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return unreadNotifications.Count;
    }

    private Guid RequireUser()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            throw new UnauthenticatedException();
        }
        return userId;
    }
}
