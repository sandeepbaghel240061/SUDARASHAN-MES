using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Energy;

public static class DependencyInjection
{
    /// <summary>Registers energy meters, readings, emission factors and the consumption summary.</summary>
    public static IServiceCollection AddMesEnergy(this IServiceCollection services)
    {
        services.AddScoped<IEnergyService, EnergyService>();
        services.AddExcelListExport<EnergyMeterDto>("energy-meters", "Energy meters", "Energy", Permissions.Energy.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IEnergyService>().ListMetersAsync(page, new EnergyMeterFilter(null, null), cancellationToken));
        return services;
    }
}
