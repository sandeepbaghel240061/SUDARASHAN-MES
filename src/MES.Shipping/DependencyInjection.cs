using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Shipping;

public static class DependencyInjection
{
    /// <summary>Registers packaging and shipping: cartons, pallets, containers, serial packing, shipments and serial trace.</summary>
    public static IServiceCollection AddMesShipping(this IServiceCollection services)
    {
        services.AddScoped<IShippingService, ShippingService>();
        services.AddExcelListExport<PackUnitDto>("pack-units", "Pack units", "Shipping", Permissions.Shipping.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IShippingService>().ListPackUnitsAsync(page, new PackUnitFilter(null, null), cancellationToken));
        services.AddExcelListExport<ShipmentDto>("shipments", "Shipments", "Shipping", Permissions.Shipping.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IShippingService>().ListShipmentsAsync(page, new ShipmentFilter(null, null), cancellationToken));
        return services;
    }
}
