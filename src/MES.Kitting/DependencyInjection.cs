using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Kitting;

public static class DependencyInjection
{
    /// <summary>Registers kitting: kits per production order with pick lines, staging and issue to the order.</summary>
    public static IServiceCollection AddMesKitting(this IServiceCollection services)
    {
        services.AddScoped<IKitService, KitService>();
        services.AddExcelListExport<KitDto>("kits", "Kits", "Inventory", Permissions.Kitting.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IKitService>().ListAsync(page, new KitFilter(null, null), cancellationToken));
        return services;
    }
}
