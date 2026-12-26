using System.Text;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Reporting;
using MES.Notification;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.Reporting;

public sealed record ReportScheduleRequest(
    Guid ReportDefinitionId,
    ReportFrequency Frequency,
    int HourUtc,
    DayOfWeek? DayOfWeek,
    int? DayOfMonth,
    string Recipients);

public sealed record ReportScheduleDto(
    Guid Id,
    Guid ReportDefinitionId,
    string ReportName,
    ReportFrequency Frequency,
    int HourUtc,
    DayOfWeek? DayOfWeek,
    int? DayOfMonth,
    string Recipients,
    bool IsActive,
    string Owner,
    DateTimeOffset NextRunAtUtc,
    DateTimeOffset? LastRunAtUtc,
    bool? LastRunSucceeded,
    string? LastError);

public interface IReportScheduleService
{
    Task<IReadOnlyList<ReportScheduleDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<ReportScheduleDto> CreateAsync(ReportScheduleRequest request, CancellationToken cancellationToken = default);
    Task<ReportScheduleDto> UpdateAsync(Guid scheduleId, ReportScheduleRequest request, CancellationToken cancellationToken = default);
    Task<ReportScheduleDto> SetActiveAsync(Guid scheduleId, bool isActive, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid scheduleId, CancellationToken cancellationToken = default);

    /// <summary>Sends the report now, outside the schedule. The next scheduled run stays as it is.</summary>
    Task<ReportScheduleDto> RunNowAsync(Guid scheduleId, CancellationToken cancellationToken = default);

    /// <summary>Sends every active report whose time has come (background work of the current tenant). Returns the number sent.</summary>
    Task<int> RunDueAsync(CancellationToken cancellationToken = default);
}

internal sealed class ReportScheduleService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ReportService reportService,
    IEmailSender emailSender,
    ILogger<ReportScheduleService> logger) : IReportScheduleService
{
    public async Task<IReadOnlyList<ReportScheduleDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var schedules = await db.ReportSchedules.AsNoTracking().OrderBy(schedule => schedule.NextRunAtUtc).ToListAsync(cancellationToken);
        var names = await ReportNamesAsync(schedules.Select(schedule => schedule.ReportDefinitionId), cancellationToken);
        return schedules.Select(schedule => ToDto(schedule, names)).ToList();
    }

    public async Task<ReportScheduleDto> CreateAsync(ReportScheduleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        await EnsureReportExistsAsync(request.ReportDefinitionId, cancellationToken);
        var schedule = new ReportSchedule(
            request.ReportDefinitionId, request.Frequency, request.HourUtc, request.DayOfWeek, request.DayOfMonth,
            request.Recipients, guard.ActorName, clock.UtcNow);
        db.ReportSchedules.Add(schedule);
        audit.Record(AuditAction.BusinessEvent, nameof(ReportSchedule), schedule.Id.ToString(), $"Report schedule created ({schedule.Frequency}, {schedule.Recipients})");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(schedule, cancellationToken);
    }

    public async Task<ReportScheduleDto> UpdateAsync(Guid scheduleId, ReportScheduleRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        schedule.Reconfigure(request.Frequency, request.HourUtc, request.DayOfWeek, request.DayOfMonth, request.Recipients, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ReportSchedule), schedule.Id.ToString(), $"Report schedule changed ({schedule.Frequency}, {schedule.Recipients})");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(schedule, cancellationToken);
    }

    public async Task<ReportScheduleDto> SetActiveAsync(Guid scheduleId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        schedule.SetActive(isActive, clock.UtcNow);
        audit.Record(AuditAction.BusinessEvent, nameof(ReportSchedule), schedule.Id.ToString(), isActive ? "Report schedule switched on" : "Report schedule switched off");
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(schedule, cancellationToken);
    }

    public async Task DeleteAsync(Guid scheduleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        db.ReportSchedules.Remove(schedule);
        audit.Record(AuditAction.BusinessEvent, nameof(ReportSchedule), schedule.Id.ToString(), "Report schedule deleted");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ReportScheduleDto> RunNowAsync(Guid scheduleId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Reporting.Design, cancellationToken);
        var schedule = await LoadAsync(scheduleId, cancellationToken);
        if (!emailSender.IsConfigured)
        {
            throw new ConflictException("E-mail is not set up (Notification:Smtp:Host is empty), so the report cannot be sent.");
        }
        await SendAsync(schedule, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(schedule, cancellationToken);
    }

    public async Task<int> RunDueAsync(CancellationToken cancellationToken = default)
    {
        if (!emailSender.IsConfigured)
        {
            return 0;
        }
        var now = clock.UtcNow;
        var dueSchedules = await db.ReportSchedules
            .Where(schedule => schedule.IsActive && schedule.NextRunAtUtc <= now)
            .OrderBy(schedule => schedule.NextRunAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        var sentCount = 0;
        foreach (var schedule in dueSchedules)
        {
            if (await SendAsync(schedule, cancellationToken))
            {
                sentCount++;
            }
        }
        if (dueSchedules.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        return sentCount;
    }

    // ---- helpers ----------------------------------------------------------------------------------

    /// <summary>Runs the report and mails it to every recipient. The result is written on the schedule; nothing is saved here.</summary>
    private async Task<bool> SendAsync(ReportSchedule schedule, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        try
        {
            var definition = await db.ReportDefinitions.AsNoTracking()
                .FirstOrDefaultAsync(existing => existing.Id == schedule.ReportDefinitionId, cancellationToken)
                ?? throw new InvalidOperationException("The saved report does not exist any more.");
            var csv = await reportService.RunDefinitionAsSystemAsync(definition, cancellationToken);
            var attachment = new EmailAttachment($"{definition.Code}-{now:yyyyMMdd-HHmm}.csv", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv");
            foreach (var recipient in schedule.RecipientList)
            {
                await emailSender.SendAsync(
                    recipient,
                    $"[SUDARASHAN-MES] Report {definition.Name}",
                    $"The report '{definition.Name}' is attached, run on {now:yyyy-MM-dd HH:mm} UTC.",
                    [attachment],
                    cancellationToken);
            }
            schedule.RecordRun(true, null, now);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Scheduled report {ScheduleId} failed", schedule.Id);
            schedule.RecordRun(false, exception.Message, now);
            return false;
        }
    }

    private async Task<ReportSchedule> LoadAsync(Guid scheduleId, CancellationToken cancellationToken)
        => await db.ReportSchedules.FirstOrDefaultAsync(existing => existing.Id == scheduleId, cancellationToken)
            ?? throw new NotFoundException("ReportSchedule", scheduleId);

    private async Task EnsureReportExistsAsync(Guid reportDefinitionId, CancellationToken cancellationToken)
    {
        if (!await db.ReportDefinitions.AnyAsync(definition => definition.Id == reportDefinitionId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(ReportScheduleRequest.ReportDefinitionId), "Choose a saved report.");
        }
    }

    private async Task<Dictionary<Guid, string>> ReportNamesAsync(IEnumerable<Guid> reportDefinitionIds, CancellationToken cancellationToken)
    {
        var ids = reportDefinitionIds.Distinct().ToList();
        return await db.ReportDefinitions.AsNoTracking()
            .Where(definition => ids.Contains(definition.Id))
            .ToDictionaryAsync(definition => definition.Id, definition => definition.Name, cancellationToken);
    }

    private async Task<ReportScheduleDto> ToDtoAsync(ReportSchedule schedule, CancellationToken cancellationToken)
        => ToDto(schedule, await ReportNamesAsync([schedule.ReportDefinitionId], cancellationToken));

    private static ReportScheduleDto ToDto(ReportSchedule schedule, Dictionary<Guid, string> names) => new(
        schedule.Id, schedule.ReportDefinitionId, names.GetValueOrDefault(schedule.ReportDefinitionId, "(deleted report)"),
        schedule.Frequency, schedule.HourUtc, schedule.DayOfWeek, schedule.DayOfMonth, schedule.Recipients, schedule.IsActive,
        schedule.Owner, schedule.NextRunAtUtc, schedule.LastRunAtUtc, schedule.LastRunSucceeded, schedule.LastError);
}

/// <summary>Settings of the scheduled report delivery (configuration section "Reporting").</summary>
public sealed class ReportDeliveryOptions
{
    /// <summary>Run the delivery in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunScheduledDelivery { get; set; } = true;

    public int CheckIntervalSeconds { get; set; } = 60;
}

/// <summary>Looks every minute, for every active tenant, for reports whose time has come and mails them.</summary>
internal sealed class ReportDeliveryService(
    IServiceScopeFactory scopeFactory,
    IOptions<ReportDeliveryOptions> options,
    ILogger<ReportDeliveryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(10, options.Value.CheckIntervalSeconds)));
        try
        {
            do
            {
                await DeliverForAllTenantsAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }

    private async Task DeliverForAllTenantsAsync(CancellationToken stoppingToken)
    {
        IReadOnlyList<Guid> tenantIds;
        try
        {
            await using var listScope = scopeFactory.CreateAsyncScope();
            tenantIds = await listScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>().ActiveTenantIdsAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("Report delivery could not list tenants: {Error}", exception.Message);
            return;
        }
        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>().Enter(tenantId, "system:report-delivery");
                var sent = await tenantServiceScope.ServiceProvider.GetRequiredService<IReportScheduleService>().RunDueAsync(stoppingToken);
                if (sent > 0)
                {
                    logger.LogInformation("Report delivery for tenant {TenantId}: {Sent} reports sent", tenantId, sent);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning("Report delivery for tenant {TenantId} failed: {Error}", tenantId, exception.Message);
            }
        }
    }
}
