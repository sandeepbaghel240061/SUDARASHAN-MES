using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Engineering;

public static class DependencyInjection
{
    /// <summary>Registers the product-engineering module (BOM, routing, change orders, equipment and resources).</summary>
    public static IServiceCollection AddMesEngineering(this IServiceCollection services)
    {
        services.AddScoped<EngineeringData>();
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, BomImportDefinition>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, RoutingImportDefinition>();
        services.AddScoped<IRoutingService, RoutingService>();
        services.AddScoped<IChangeOrderService, ChangeOrderService>();
        services.AddScoped<IResourceService, ResourceService>();
        services.AddExcelListExport<EquipmentDto>("equipment", "Equipment", "Engineering", Permissions.Engineering.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IResourceService>().ListEquipmentAsync(page, null, cancellationToken));
        services.AddExcelListExport<ResourceDto>("resources", "Manufacturing resources", "Engineering", Permissions.Engineering.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IResourceService>().ListResourcesAsync(page, null, cancellationToken));
        services.AddExcelListExport<ChangeOrderSummaryDto>("change-orders", "Change orders", "Engineering", Permissions.Engineering.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IChangeOrderService>().ListAsync(page, null, cancellationToken));
        services.AddScoped<IProjectRevisionReleaser, ProjectRevisionReleaser>();
        return services;
    }
}
