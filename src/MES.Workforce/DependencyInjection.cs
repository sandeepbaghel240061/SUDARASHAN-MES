using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Workforce;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the workforce module: skills, the skill matrix, operator qualifications and labor reporting, and
    /// the production check that an operator is qualified for the skill an operation needs.
    /// </summary>
    public static IServiceCollection AddMesWorkforce(this IServiceCollection services)
    {
        services.AddScoped<QualificationChecker>();
        services.AddScoped<IWorkforceService, WorkforceService>();
        services.AddScoped<IOperationReadinessCheck, WorkforceReadinessCheck>();
        return services;
    }
}
