using MES.Application.Organization;
using MES.Domain.Common;
using MES.Domain.Organization;
using MES.Shared.Security;

namespace MES.Application.Spreadsheets.Definitions;

/// <summary>
/// One level of the organization hierarchy (work centers, machines, warehouses, storage locations). A code is only
/// unique below its parent, so the sheet names the parent by its code and a row is identified by parent and code.
/// </summary>
internal abstract class OrganizationLevelImportDefinition(
    OrganizationLevel organizationLevel,
    IOrganizationService organizationService) : MasterDataImportDefinition
{
    private Dictionary<string, List<Guid>> _parentIdsByParentCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, OrganizationUnitDto> _existingUnitsByKey = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<Guid, string> _parentCodesById = [];

    private OrganizationLevel ParentLevel => OrganizationLevels.ParentOf(organizationLevel)
        ?? throw new InvalidOperationException("A top level cannot be imported with a parent.");

    private string ParentColumn => OrganizationLevels.DisplayName(ParentLevel) + " code";

    public override string Section => "Organization";
    public override string ImportPermission => Permissions.Organization.Manage;
    public override string ExportPermission => Permissions.Organization.Read;

    protected abstract IReadOnlyList<SpreadsheetColumn> LevelColumns { get; }
    protected abstract IEnumerable<string?> LevelCells(OrganizationUnitDto unit);
    protected abstract OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row);

    public override IReadOnlyList<SpreadsheetColumn> Columns =>
    [
        new(ParentColumn, $"Code of the {OrganizationLevels.DisplayName(ParentLevel).ToLowerInvariant()} this belongs to.", true, "SMP-PARENT"),
        new("Code", "Code, unique within the parent.", true, "SMP-01"),
        new("Name", "Name.", true, "Name"),
        new("Description", "Free text.", false, ""),
        .. LevelColumns,
    ];

    public override string? KeyOf(ImportRowValues row)
    {
        return $"{row.RequiredCode(ParentColumn)}/{row.RequiredCode("Code")}";
    }

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var parents = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(ParentLevel, null, pageRequest, cancellationToken));
        var parentCodesById = parents.ToDictionary(parent => parent.Id, parent => parent.Code);
        var units = await ReadAllPagesAsync(
            search,
            includeInactive,
            pageRequest => organizationService.ListAsync(organizationLevel, null, pageRequest, cancellationToken));
        return units.Select(unit => (IReadOnlyList<string>)Row(
            [
                unit.ParentId is { } parentId ? parentCodesById.GetValueOrDefault(parentId) : null,
                unit.Code,
                unit.Name,
                unit.Description,
                .. LevelCells(unit),
            ])).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        var parents = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(ParentLevel, null, pageRequest, cancellationToken));
        _parentCodesById = parents.ToDictionary(parent => parent.Id, parent => parent.Code);
        _parentIdsByParentCode = parents
            .GroupBy(parent => parent.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(parent => parent.Id).ToList(), StringComparer.OrdinalIgnoreCase);
        var units = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(organizationLevel, null, pageRequest, cancellationToken));
        _existingUnitsByKey = units
            .Where(unit => unit.ParentId is { } parentId && _parentCodesById.ContainsKey(parentId))
            .GroupBy(unit => $"{_parentCodesById[unit.ParentId!.Value]}/{unit.Code}", StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        // The sample belongs to the first parent that exists, so it can be imported as it is.
        var firstParentCode = _parentCodesById.Values.OrderBy(parentCode => parentCode).FirstOrDefault() ?? "";
        return Task.FromResult<IReadOnlyDictionary<string, string>>(
            new Dictionary<string, string> { [ParentColumn] = firstParentCode });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return Task.FromResult(_existingUnitsByKey.ContainsKey(key));
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var parentCode = row.RequiredCode(ParentColumn);
        if (!_parentIdsByParentCode.TryGetValue(parentCode, out var parentIds))
        {
            throw new DomainException($"Unknown {OrganizationLevels.DisplayName(ParentLevel).ToLowerInvariant()} '{parentCode}'.");
        }
        if (parentIds.Count > 1)
        {
            throw new DomainException($"{ParentColumn} '{parentCode}' is not unique; it exists more than once.");
        }
        var request = new OrganizationUnitRequest
        {
            Level = organizationLevel,
            ParentId = parentIds[0],
            Code = row.RequiredCode("Code"),
            Name = row.RequiredText("Name"),
            Description = row.OptionalText("Description"),
        };
        request = ApplyLevelValues(request, row);
        if (recordExists)
        {
            var existingUnit = _existingUnitsByKey[$"{parentCode}/{request.Code}"];
            request = request with { Version = existingUnit.Version };
            await organizationService.UpdateAsync(organizationLevel, existingUnit.Id, request, cancellationToken);
        }
        else
        {
            await organizationService.CreateAsync(request, cancellationToken);
        }
    }
}

internal sealed class WorkCenterImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.WorkCenter, organizationService)
{
    public override string Key => "work-centers";
    public override string Title => "Work centers";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Capacity per hour", "Units the work center can process per hour.", false, "120"),
        new("Cost center", "Cost center code.", false, "CC-100"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.CapacityPerHour is { } capacity ? Number(capacity) : null;
        yield return unit.CostCenter;
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with
        {
            CapacityPerHour = row.OptionalText("Capacity per hour") is null ? null : row.OptionalDecimal("Capacity per hour"),
            CostCenter = row.OptionalText("Cost center"),
        };
    }
}

internal sealed class MachineImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Machine, organizationService)
{
    public override string Key => "machines";
    public override string Title => "Machines";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Machine type", "For example CNC, Press or Welder.", false, "CNC"),
        new("Manufacturer", "Manufacturer name.", false, "DMG Mori"),
        new("Model", "Model name.", false, "NLX 2500"),
        new("Serial number", "Manufacturer serial number.", false, "SN-1002"),
        new("Commissioned on", "Date as yyyy-mm-dd.", false, "2024-05-01"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.MachineType;
        yield return unit.Manufacturer;
        yield return unit.Model;
        yield return unit.SerialNumber;
        yield return Date(unit.CommissionedOn);
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with
        {
            MachineType = row.OptionalText("Machine type"),
            Manufacturer = row.OptionalText("Manufacturer"),
            Model = row.OptionalText("Model"),
            SerialNumber = row.OptionalText("Serial number"),
            CommissionedOn = row.OptionalDate("Commissioned on"),
        };
    }
}

internal sealed class WarehouseImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Warehouse, organizationService)
{
    public override string Key => "warehouses";
    public override string Title => "Warehouses";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Warehouse type", "One of: " + string.Join(", ", Enum.GetNames<WarehouseType>()) + ".", false, "RawMaterial"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.WarehouseType?.ToString();
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with { WarehouseType = row.OptionalEnum<WarehouseType>("Warehouse type") };
    }
}

internal sealed class StorageLocationImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.StorageLocation, organizationService)
{
    public override string Key => "storage-locations";
    public override string Title => "Storage locations";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Location type", "One of: " + string.Join(", ", Enum.GetNames<StorageLocationType>()) + ".", false, "Bin"),
        new("Blocked", "Yes or No.", false, "No"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.StorageLocationType?.ToString();
        yield return YesNo(unit.IsBlocked ?? false);
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with
        {
            StorageLocationType = row.OptionalEnum<StorageLocationType>("Location type"),
            IsBlocked = row.OptionalBoolean("Blocked"),
        };
    }
}
