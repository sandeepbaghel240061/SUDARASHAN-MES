using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Integration;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the integration module: connections and field-mapped flows to ERP, PLM and other systems, inbound
    /// materials and production orders, and the outbound message queue (the production module reports order status
    /// and confirmations through it). Configure <see cref="IntegrationOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesIntegration(this IServiceCollection services)
    {
        services.AddHttpClient(ConnectionService.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.TryAddSingleton<IIntegrationSecrets, ConfigurationIntegrationSecrets>();
        services.AddScoped<IntegrationData>();
        services.AddScoped<IConnectionService, ConnectionService>();
        services.AddScoped<IFlowService, FlowService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IInboundService, InboundService>();
        services.AddScoped<IInboundProcessor, InboundProcessor>();
        services.AddScoped<IInboundHandler, MaterialInboundHandler>();
        services.AddScoped<IInboundHandler, ProductionOrderInboundHandler>();
        services.AddScoped<IOutboundDelivery, OutboundDelivery>();
        services.AddScoped<IIntegrationHousekeeping, IntegrationHousekeeping>();
        services.Replace(ServiceDescriptor.Scoped<IOutboundEventPublisher, OutboundEventPublisher>());
        return services;
    }

    /// <summary>Runs the message sender and the archiving in this host (enable it in exactly one host).</summary>
    public static IServiceCollection AddMesIntegrationHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<IntegrationHousekeepingService>();
        }
        return services;
    }
}
