using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.SupplierQuality;

public static class DependencyInjection
{
    /// <summary>Registers supplier corrective actions and the supplier scorecard.</summary>
    public static IServiceCollection AddMesSupplierQuality(this IServiceCollection services)
    {
        services.AddScoped<ISupplierQualityService, SupplierQualityService>();
        services.AddExcelListExport<ScarDto>("supplier-corrective-actions", "Supplier corrective actions", "Quality", Permissions.SupplierQuality.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<ISupplierQualityService>().ListScarsAsync(page, new ScarFilter(null, null, null), cancellationToken));
        return services;
    }
}
