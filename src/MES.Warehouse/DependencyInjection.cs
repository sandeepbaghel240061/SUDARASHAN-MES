using MES.Shared.Security;
using MES.Application.Spreadsheets;
using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Warehouse;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the inventory module: stock, lots, serial numbers, the movement ledger, order material and
    /// backflush stock posting. Configure <see cref="InventoryOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesWarehouse(this IServiceCollection services)
    {
        services.AddScoped<InventoryData>();
        services.AddScoped<StockLedger>();
        services.AddScoped<MovementReader>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<ILotService, LotService>();
        services.AddExcelListExport<StockRowDto>("stock", "Stock", "Inventory", Permissions.Inventory.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IInventoryService>().StockAsync(page, new StockFilter(), cancellationToken));
        services.AddExcelListExport<LotSummaryDto>("material-lots", "Material lots", "Inventory", Permissions.Inventory.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<ILotService>().ListLotsAsync(page, new LotFilter(), cancellationToken));
        services.AddExcelListExport<SerialDto>("serial-numbers", "Serial numbers", "Inventory", Permissions.Inventory.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<ILotService>().ListSerialNumbersAsync(page, new SerialFilter(), cancellationToken));
        services.AddScoped<IOrderMaterialService, OrderMaterialService>();
        services.AddScoped<IInventoryHousekeeping, InventoryHousekeeping>();
        services.Replace(ServiceDescriptor.Scoped<IOrderMaterialPosting, BackflushStockPosting>());
        services.Replace(ServiceDescriptor.Scoped<ISparePartStock, SparePartStock>());
        services.Replace(ServiceDescriptor.Scoped<IDispensedLotStock, DispensedLotStock>());
        services.Replace(ServiceDescriptor.Scoped<IFinishedGoodsStock, FinishedGoodsStock>());
        return services;
    }

    /// <summary>Runs the inventory housekeeping (lot expiry, archiving of old movements) in this host.</summary>
    public static IServiceCollection AddMesWarehouseHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<InventoryHousekeepingService>();
        }
        return services;
    }
}
