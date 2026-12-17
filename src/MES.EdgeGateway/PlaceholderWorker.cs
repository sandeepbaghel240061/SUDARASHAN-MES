namespace MES.EdgeGateway;

/// <summary>
/// Placeholder for the edge gateway (roadmap Phase 5). It performs NO machine communication,
/// buffering or data collection. It only reports its status at start-up so that deployments
/// can include the host without anyone mistaking it for a working gateway.
/// </summary>
public sealed class PlaceholderWorker(ILogger<PlaceholderWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogWarning(
            "MES.EdgeGateway is a placeholder (planned for Phase 5). No machine protocols are implemented; nothing is collected.");
        return Task.CompletedTask;
    }
}
