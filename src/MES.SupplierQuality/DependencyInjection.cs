using Microsoft.Extensions.DependencyInjection;

namespace MES.SupplierQuality;

public static class DependencyInjection
{
    /// <summary>Registers supplier corrective actions and the supplier scorecard.</summary>
    public static IServiceCollection AddMesSupplierQuality(this IServiceCollection services)
    {
        services.AddScoped<ISupplierQualityService, SupplierQualityService>();
        return services;
    }
}
