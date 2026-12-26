using MES.MachineIntegration.Drivers;
using MES.MachineIntegration.Integrator;
using MES.MachineIntegration.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.MachineIntegration;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the machine integration module on the MES server: machine configuration, edge gateway sync,
    /// monitoring, alarms, Andon and background housekeeping. Configure <see cref="MachineIntegrationOptions"/>
    /// in the host. The host may register its own <see cref="ILiveUpdatePublisher"/> (for example SignalR).
    /// </summary>
    public static IServiceCollection AddMesMachineIntegration(this IServiceCollection services)
    {
        services.AddScoped<MachineData>();
        services.AddScoped<MachineProductionReporter>();
        services.AddScoped<AndonEscalator>();

        services.AddScoped<IMachineConfigurationService, MachineConfigurationService>();
        services.AddScoped<MachineMonitoringService>();
        services.AddScoped<IMachineMonitoringService>(
            serviceProvider => serviceProvider.GetRequiredService<MachineMonitoringService>());
        services.AddScoped<IAndonService, AndonService>();
        services.AddScoped<IEdgeGatewayAuthenticator, EdgeGatewayAuthenticator>();
        services.AddScoped<IEdgeSyncService, EdgeSyncService>();
        services.AddScoped<IMachineHousekeeping, MachineHousekeeping>();

        // Machine Integrator: action groups, formulas, the action queue.
        services.AddScoped<ActionTriggerService>();
        services.AddScoped<ActionRunner>();
        services.AddScoped<EdgeIntegratorSync>();
        services.AddScoped<IIntegratorConfigurationService, IntegratorConfigurationService>();
        services.AddScoped<IIntegratorMonitoringService, IntegratorMonitoringService>();
        services.AddScoped<IActionProcessor, ActionProcessor>();

        services.TryAddSingleton<ILiveUpdatePublisher, NoLiveUpdates>();
        return services;
    }

    /// <summary>Runs the machine housekeeping in this host when MachineIntegration:RunHousekeeping is true.</summary>
    public static IServiceCollection AddMesMachineHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<MachineHousekeepingService>();
        }
        return services;
    }

    /// <summary>
    /// Runs the Machine Integrator action processor in this host when MachineIntegration:Integrator:RunProcessor is
    /// true (it follows MachineIntegration:RunHousekeeping when not set). Enable in exactly one host.
    /// </summary>
    public static IServiceCollection AddMesActionProcessor(this IServiceCollection services, bool runProcessor)
    {
        if (runProcessor)
        {
            services.AddHostedService<ActionProcessorService>();
        }
        return services;
    }

    /// <summary>Registers the protocol drivers (used by the edge gateway, not by the MES server).</summary>
    public static IServiceCollection AddMesMachineDrivers(this IServiceCollection services)
    {
        services.AddHttpClient("machine-rest");
        services.AddSingleton<IDriverFactory, DriverFactory>();
        return services;
    }
}
