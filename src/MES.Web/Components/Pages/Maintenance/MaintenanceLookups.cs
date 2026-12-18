using MES.Maintenance;
using MES.Production;
using MES.Shared.Paging;
using MES.Warehouse;
using MES.Web.Services;

namespace MES.Web.Components.Pages.Maintenance;

/// <summary>Lookups shared by the maintenance pages (equipment, tool, work center, machine and location pickers).</summary>
public static class MaintenanceLookups
{
    public static async Task<IReadOnlyList<EquipmentMaintenanceDto>> EquipmentAsync(this Backend backend)
    {
        var (_, equipment) = await backend.TryAsync<IEquipmentMaintenanceService, IReadOnlyList<EquipmentMaintenanceDto>>(
            equipmentService => equipmentService.EquipmentAsync(null, null));
        return equipment ?? [];
    }

    public static async Task<IReadOnlyList<ManagedToolDto>> ToolsAsync(this Backend backend)
    {
        var filter = new ToolFilter(null, null, false, false, false);
        var (_, tools) = await backend.TryAsync<IToolManagementService, PagedResult<ManagedToolDto>>(
            toolService => toolService.ListAsync(new PageRequest(1, 500), filter));
        if (tools is null)
        {
            return [];
        }
        return tools.Items;
    }

    public static async Task<IReadOnlyList<WorkCenterOptionDto>> WorkCentersAsync(this Backend backend)
    {
        var (_, workCenters) = await backend.TryAsync<IShopFloorService, IReadOnlyList<WorkCenterOptionDto>>(
            shopFloorService => shopFloorService.WorkCentersAsync(null));
        return workCenters ?? [];
    }

    public static async Task<IReadOnlyList<LocationOptionDto>> LocationsAsync(this Backend backend, Guid? plantId)
    {
        var (_, locations) = await backend.TryAsync<IInventoryService, IReadOnlyList<LocationOptionDto>>(
            inventoryService => inventoryService.LocationsAsync(plantId));
        return locations ?? [];
    }

    public static string Hours(decimal? hours)
    {
        if (hours is not { } value)
        {
            return "–";
        }
        return value.ToString("0.0") + " h";
    }

    public static string Minutes(decimal? minutes)
    {
        if (minutes is not { } value)
        {
            return "–";
        }
        if (value >= 120)
        {
            return (value / 60m).ToString("0.0") + " h";
        }
        return value.ToString("0") + " min";
    }

    public static DateOnly? ToDateOnly(DateTime? value)
    {
        if (value is not { } dateTime)
        {
            return null;
        }
        return DateOnly.FromDateTime(dateTime);
    }

    public static DateTime? ToDateTime(DateOnly? value)
    {
        if (value is not { } date)
        {
            return null;
        }
        return date.ToDateTime(TimeOnly.MinValue);
    }
}
