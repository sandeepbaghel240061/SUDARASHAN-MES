using Microsoft.Extensions.DependencyInjection;

namespace MES.Notification;

public static class DependencyInjection
{
    /// <summary>Registers in-app notifications and the e-mail outbox (configure <see cref="SmtpOptions"/> in the host).</summary>
    public static IServiceCollection AddMesNotification(this IServiceCollection services)
    {
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IEmailDispatcher, EmailDispatcher>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
