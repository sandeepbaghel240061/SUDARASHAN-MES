using MES.Application.Abstractions;
using MES.Domain.Notifications;
using MES.Domain.ProcessEngine;
using MES.Notification;
using MES.ProcessEngine.Engine;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.ProcessEngine;

public sealed record ProcessHousekeepingResult(
    int TimersCompleted,
    int EventTimeouts,
    int SchedulesStarted,
    int Escalations,
    int StepsArchived);

public interface IProcessHousekeeping
{
    /// <summary>One round of background work for the current tenant (the caller sets the tenant).</summary>
    Task<ProcessHousekeepingResult> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Background work of the workflow engine: completes due timers (delays, retries, handshake polls), ends event waits
/// whose time limit passed with the outcome "timeout", starts scheduled processes, escalates overdue tasks to the
/// escalation role, and moves the step history of finished instances older than the live window to the historical
/// database (ODS). Instances, tasks and variables always stay in the live database.
/// </summary>
internal sealed class ProcessHousekeeping(
    IApplicationDbContext dbContext,
    ProcessRuntime runtime,
    INotificationService notificationService,
    IProcessHistoryArchive archive,
    IClock clock,
    IOptions<ProcessEngineOptions> options) : IProcessHousekeeping
{
    private const string SystemActor = "system:process-engine";
    private const int RoundLimit = 200;

    public async Task<ProcessHousekeepingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var timersCompleted = await CompleteDueTasksAsync(ProcessTaskKind.Timer, "elapsed", cancellationToken);
        var eventTimeouts = await CompleteDueTasksAsync(ProcessTaskKind.Event, "timeout", cancellationToken);
        var schedulesStarted = await StartScheduledProcessesAsync(cancellationToken);
        var escalations = await EscalateOverdueTasksAsync(cancellationToken);
        var stepsArchived = await ArchiveStepsAsync(cancellationToken);
        return new ProcessHousekeepingResult(timersCompleted, eventTimeouts, schedulesStarted, escalations, stepsArchived);
    }

    private async Task<int> CompleteDueTasksAsync(ProcessTaskKind kind, string outcome, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var dueTasks = await dbContext.ProcessTasks
            .Where(task => task.Status == ProcessTaskStatus.Open && task.Kind == kind && task.DueAtUtc != null && task.DueAtUtc <= now)
            .OrderBy(task => task.DueAtUtc)
            .Take(RoundLimit)
            .ToListAsync(cancellationToken);
        var completed = 0;
        foreach (var task in dueTasks)
        {
            task.CompleteBySystem(outcome, null, now, SystemActor);
            await runtime.ResumeAfterTaskAsync(task, null, SystemActor, 0, cancellationToken);
            completed++;
        }
        if (completed > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return completed;
    }

    private async Task<int> StartScheduledProcessesAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var dueTriggers = await dbContext.ProcessTriggers
            .Where(trigger => trigger.IsActive && trigger.Kind == ProcessTriggerKind.Schedule && trigger.NextRunAtUtc != null && trigger.NextRunAtUtc <= now)
            .Take(RoundLimit)
            .ToListAsync(cancellationToken);
        var started = 0;
        foreach (var trigger in dueTriggers)
        {
            if (await runtime.StartFromTriggerAsync(trigger, null, SystemActor, cancellationToken))
            {
                started++;
            }
        }
        if (dueTriggers.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return started;
    }

    private async Task<int> EscalateOverdueTasksAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var tasks = await dbContext.ProcessTasks
            .Where(task => task.Status == ProcessTaskStatus.Open
                && task.EscalateAtUtc != null && task.EscalateAtUtc <= now
                && task.EscalatedAtUtc == null && task.EscalationRole != null)
            .Take(RoundLimit)
            .ToListAsync(cancellationToken);
        foreach (var task in tasks)
        {
            await notificationService.NotifyRoleAsync(
                new RoleNotification(
                    task.EscalationRole!,
                    $"Overdue task: {task.Title}",
                    $"Task '{task.Title}' of process {task.InstanceNumber} has been waiting for role {task.AssignedRole} since {task.CreatedAtUtc:u}.",
                    NotificationSeverity.Warning,
                    null,
                    nameof(ProcessTask),
                    task.Id,
                    true),
                cancellationToken);
            task.MarkEscalated(now);
        }
        if (tasks.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return tasks.Count;
    }

    private async Task<int> ArchiveStepsAsync(CancellationToken cancellationToken)
    {
        if (!archive.IsConfigured)
        {
            return 0;
        }
        var settings = options.Value;
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveHistoryDays));
        var batchSize = Math.Max(100, settings.ArchiveBatchSize);
        var oldSteps = await (
            from step in dbContext.ProcessStepRecords.AsNoTracking()
            join instance in dbContext.ProcessInstances.AsNoTracking() on step.ProcessInstanceId equals instance.Id
            where instance.FinishedAtUtc != null && instance.FinishedAtUtc < liveCutoff
            orderby step.FinishedAtUtc
            select new { Step = step, instance.ProcessCode })
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (oldSteps.Count == 0)
        {
            return 0;
        }
        var archivedSteps = oldSteps
            .Select(entry => new ArchivedProcessStep(
                entry.Step.Id,
                entry.Step.TenantId,
                entry.Step.ProcessInstanceId,
                string.Empty,
                entry.ProcessCode,
                entry.Step.Sequence,
                entry.Step.NodeId,
                entry.Step.NodeName,
                entry.Step.ActivityType,
                entry.Step.Outcome.ToString(),
                entry.Step.OutcomeName,
                entry.Step.Message,
                entry.Step.Attempt,
                entry.Step.StartedAtUtc,
                entry.Step.FinishedAtUtc,
                entry.Step.Actor))
            .ToList();
        // Write to the archive first; only then remove from the live database. A retry skips what is archived.
        await archive.ArchiveStepsAsync(archivedSteps, cancellationToken);
        var movedIds = oldSteps.Select(entry => entry.Step.Id).ToList();
        await dbContext.ProcessStepRecords
            .Where(step => movedIds.Contains(step.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return oldSteps.Count;
    }
}

/// <summary>Runs <see cref="IProcessHousekeeping"/> for every active tenant at a fixed interval.</summary>
internal sealed class ProcessHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<ProcessEngineOptions> options,
    ILogger<ProcessHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(2, options.Value.HousekeepingIntervalSeconds));
        using var timer = new PeriodicTimer(interval);
        do
        {
            await RunForAllTenantsAsync(stoppingToken);
        }
        while (await WaitForNextRoundAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitForNextRoundAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task RunForAllTenantsAsync(CancellationToken stoppingToken)
    {
        IReadOnlyList<Guid> tenantIds;
        try
        {
            await using var listScope = scopeFactory.CreateAsyncScope();
            var tenantScope = listScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
            tenantIds = await tenantScope.ActiveTenantIdsAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogWarning("Process housekeeping could not list tenants: {Error}", exception.Message);
            return;
        }
        foreach (var tenantId in tenantIds)
        {
            try
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                var tenantScope = tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
                tenantScope.Enter(tenantId, "system:process-engine");
                var housekeeping = tenantServiceScope.ServiceProvider.GetRequiredService<IProcessHousekeeping>();
                var result = await housekeeping.RunAsync(stoppingToken);
                if (result != new ProcessHousekeepingResult(0, 0, 0, 0, 0))
                {
                    logger.LogInformation("Process housekeeping for tenant {TenantId}: {Result}", tenantId, result);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Process housekeeping failed for tenant {TenantId}.", tenantId);
            }
        }
    }
}
