using MES.Application.Abstractions;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MES.RuleEngine;

/// <summary>Settings of the rule engine (configuration section "RuleEngine").</summary>
public sealed class RuleEngineOptions
{
    public const string Section = "RuleEngine";

    /// <summary>Run the rule housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 900;

    /// <summary>Rule evaluation records stay this many days in the live database (PDS) before they move to the historical database (ODS).</summary>
    public int LiveEvaluationDays { get; set; } = 30;

    public int ArchiveBatchSize { get; set; } = 5000;
}

public interface IRuleHousekeeping
{
    /// <summary>Moves old rule evaluations to the historical database for the current tenant; returns how many.</summary>
    Task<int> RunAsync(CancellationToken cancellationToken = default);
}

internal sealed class RuleHousekeeping(
    IApplicationDbContext dbContext,
    IProcessHistoryArchive archive,
    IClock clock,
    IOptions<RuleEngineOptions> options) : IRuleHousekeeping
{
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        if (!archive.IsConfigured)
        {
            return 0;
        }
        var settings = options.Value;
        var liveCutoff = clock.UtcNow.AddDays(-Math.Max(1, settings.LiveEvaluationDays));
        var oldRecords = await dbContext.RuleEvaluationRecords.AsNoTracking()
            .Where(record => record.EvaluatedAtUtc < liveCutoff)
            .OrderBy(record => record.EvaluatedAtUtc)
            .Take(Math.Max(100, settings.ArchiveBatchSize))
            .ToListAsync(cancellationToken);
        if (oldRecords.Count == 0)
        {
            return 0;
        }
        var archived = oldRecords.Select(record => new ArchivedRuleEvaluation(
            record.Id,
            record.TenantId,
            record.BusinessRuleId,
            record.RuleCode,
            record.RuleRevision,
            record.TriggerPoint,
            record.Action.ToString(),
            record.EntityType,
            record.EntityReference,
            record.Message,
            record.FactsJson,
            record.Result,
            record.EvaluatedAtUtc,
            record.Actor)).ToList();
        await archive.ArchiveRuleEvaluationsAsync(archived, cancellationToken);
        var movedIds = oldRecords.Select(record => record.Id).ToList();
        await dbContext.RuleEvaluationRecords.Where(record => movedIds.Contains(record.Id)).ExecuteDeleteAsync(cancellationToken);
        return oldRecords.Count;
    }
}

internal sealed class RuleHousekeepingService(
    IServiceScopeFactory scopeFactory,
    IOptions<RuleEngineOptions> options,
    ILogger<RuleHousekeepingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(30, options.Value.HousekeepingIntervalSeconds)));
        do
        {
            await RunForAllTenantsAsync(stoppingToken);
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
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
        try
        {
            IReadOnlyList<Guid> tenantIds;
            await using (var listScope = scopeFactory.CreateAsyncScope())
            {
                tenantIds = await listScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>().ActiveTenantIdsAsync(stoppingToken);
            }
            foreach (var tenantId in tenantIds)
            {
                await using var tenantServiceScope = scopeFactory.CreateAsyncScope();
                tenantServiceScope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>().Enter(tenantId, "system:rule-engine");
                var moved = await tenantServiceScope.ServiceProvider.GetRequiredService<IRuleHousekeeping>().RunAsync(stoppingToken);
                if (moved > 0)
                {
                    logger.LogInformation("Rule housekeeping for tenant {TenantId}: {Moved} evaluations archived.", tenantId, moved);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Rule housekeeping failed.");
        }
    }
}
