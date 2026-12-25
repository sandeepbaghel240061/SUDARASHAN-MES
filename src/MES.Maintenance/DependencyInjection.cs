using MES.Shared.Security;
using MES.Application.Spreadsheets;
using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Maintenance;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the maintenance module: maintenance plans, work orders, calibration, tool management, equipment
    /// reliability, and its production checks (equipment and tools must be usable before an operation starts; tool
    /// usage is counted when production is reported). Configure <see cref="MaintenanceOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesMaintenance(this IServiceCollection services)
    {
        services.AddScoped<MaintenanceData>();
        services.AddScoped<WorkOrderGenerator>();
        services.AddScoped<EquipmentReader>();
        services.AddScoped<IMaintenancePlanService, MaintenancePlanService>();
        services.AddScoped<IMaintenanceWorkOrderService, MaintenanceWorkOrderService>();
        services.AddScoped<ICalibrationService, CalibrationService>();
        services.AddScoped<IToolManagementService, ToolManagementService>();
        services.AddExcelListExport<WorkOrderSummaryDto>("maintenance-work-orders", "Maintenance work orders", "Maintenance", Permissions.Maintenance.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IMaintenanceWorkOrderService>().ListAsync(page, new WorkOrderFilter(null, null, null, null, null, false, false), cancellationToken));
        services.AddExcelListExport<MaintenancePlanSummaryDto>("maintenance-plans", "Maintenance plans", "Maintenance", Permissions.Maintenance.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IMaintenancePlanService>().ListAsync(page, new MaintenancePlanFilter(null, null, null, false, true), cancellationToken));
        services.AddExcelListExport<CalibrationSummaryDto>("calibrations", "Calibration records", "Maintenance", Permissions.Maintenance.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<ICalibrationService>().ListAsync(page, new CalibrationFilter(null, null, null), cancellationToken));
        services.AddExcelListExport<ManagedToolDto>("managed-tools", "Tool management", "Maintenance", Permissions.Maintenance.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IToolManagementService>().ListAsync(page, new ToolFilter(null, null, false, false, true), cancellationToken));
        services.AddScoped<IEquipmentMaintenanceService, EquipmentMaintenanceService>();
        services.AddScoped<IMaintenanceHousekeeping, MaintenanceHousekeeping>();
        services.AddScoped<MaintenanceProductionIntegration>();
        services.AddScoped<IOperationReadinessCheck>(
            serviceProvider => serviceProvider.GetRequiredService<MaintenanceProductionIntegration>());
        services.AddScoped<IOperationUsageRecorder>(
            serviceProvider => serviceProvider.GetRequiredService<MaintenanceProductionIntegration>());
        return services;
    }

    /// <summary>Runs the maintenance housekeeping (due work orders, tool usage archiving) in this host.</summary>
    public static IServiceCollection AddMesMaintenanceHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<MaintenanceHousekeepingService>();
        }
        return services;
    }
}
