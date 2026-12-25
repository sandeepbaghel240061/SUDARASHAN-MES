using MES.Shared.Security;
using MES.Application.Spreadsheets;
using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Rework;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the rework and repair module: reporting a defective unit or quantity, the decision (rework, repair,
    /// use as it is, scrap, return to supplier), numbered rework steps, re-inspection with a limit on attempts, and a summary.
    /// </summary>
    public static IServiceCollection AddMesRework(this IServiceCollection services)
    {
        services.AddScoped<IReworkService, ReworkService>();
        services.AddExcelListExport<ReworkOrderDto>("rework-orders", "Rework orders", "Production", Permissions.Rework.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IReworkService>().ListAsync(page, new ReworkFilter(null, null, null), cancellationToken));
        services.Replace(ServiceDescriptor.Scoped<IUnitBookingGate, UnitBookingGate>());
        return services;
    }
}
