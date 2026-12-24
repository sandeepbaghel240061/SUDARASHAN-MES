using MES.Deployment.Items;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Deployment;

public static class DependencyInjection
{
    /// <summary>Registers the Global Process Manager: projects, packages, deployments across sites, rollback and the global view.</summary>
    public static IServiceCollection AddMesDeployment(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DeploymentSettings>(configuration.GetSection(DeploymentSettings.Section));
        services.AddHttpClient(HttpPackageTransport.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.TryAddScoped<IPackageTransport, HttpPackageTransport>();
        services.AddScoped<IDeploymentItemHandler, ProcessDefinitionItemHandler>();
        services.AddScoped<IDeploymentItemHandler, BusinessRuleItemHandler>();
        services.AddScoped<IDeploymentItemHandler, CustomItemHandler>();
        services.AddScoped<ItemHandlers>();
        services.AddScoped<DeploymentSite>();
        services.AddScoped<DeploymentExecutor>();
        services.AddScoped<IDeploymentEnvironmentService, DeploymentEnvironmentService>();
        services.AddScoped<IDeploymentProjectService, DeploymentProjectService>();
        services.AddScoped<IDeploymentPackageService, DeploymentPackageService>();
        services.AddScoped<IDeploymentActionService, DeploymentActionService>();
        services.AddScoped<IDeploymentLandscapeService, DeploymentLandscapeService>();
        services.AddScoped<DeploymentServiceHub>();
        services.AddScoped<IDeploymentServiceHub>(serviceProvider => serviceProvider.GetRequiredService<DeploymentServiceHub>());
        services.AddScoped<IDeploymentHousekeeping, DeploymentHousekeeping>();
        return services;
    }

    /// <summary>Runs the deployment housekeeping (scheduled deployments, notifications to the primary site) in this host.</summary>
    public static IServiceCollection AddMesDeploymentHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<DeploymentHousekeepingService>();
        }
        return services;
    }
}
