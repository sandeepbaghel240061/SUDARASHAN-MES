using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.RuleEngine;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the rule engine: business rules, the gate the production and inventory modules ask before an
    /// action, and the rule log housekeeping. Configure <see cref="RuleEngineOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesRuleEngine(this IServiceCollection services)
    {
        services.AddScoped<RuleFactsBuilder>();
        services.AddScoped<IBusinessRuleService, BusinessRuleService>();
        services.AddScoped<IRuleHousekeeping, RuleHousekeeping>();
        services.Replace(ServiceDescriptor.Scoped<IBusinessRuleGate, BusinessRuleGate>());
        return services;
    }

    public static IServiceCollection AddMesRuleEngineHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<RuleHousekeepingService>();
        }
        return services;
    }
}
