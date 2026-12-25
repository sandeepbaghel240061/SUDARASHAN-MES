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
    private Dictionary<string, Guid> _parentIdsByScopedCode = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Optional hidden cell: the code of the parent's own parent. It tells two parents with the same code apart
    /// (for example plant PUN1 of two companies). The organization workbook fills it.
    /// </summary>
    public const string ParentScopeHeader = "Parent scope code";

    /// <summary>Null for a company, which is the top of the hierarchy.</summary>
    private OrganizationLevel? ParentLevel => OrganizationLevels.ParentOf(organizationLevel);

    private string ParentColumn => OrganizationLevels.DisplayName(ParentLevel!.Value) + " code";

    public override string Section => "Organization";
    public override string ImportPermission => Permissions.Organization.Manage;
    public override string ExportPermission => Permissions.Organization.Read;

    protected abstract IReadOnlyList<SpreadsheetColumn> LevelColumns { get; }
    protected abstract IEnumerable<string?> LevelCells(OrganizationUnitDto unit);
    protected abstract OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row);

    public override IReadOnlyList<SpreadsheetColumn> Columns =>
    [
        .. ParentLevel is { } parentLevel
            ? new[]
            {
                new SpreadsheetColumn(
                    ParentColumn,
                    $"Code of the {OrganizationLevels.DisplayName(parentLevel).ToLowerInvariant()} this belongs to.",
                    true,
                    "SMP-PARENT"),
            }
            : [],
        new("Code", "Code, unique within the parent.", true, "SMP-01"),
        new("Name", "Name.", true, "Sample " + OrganizationLevels.DisplayName(organizationLevel).ToLowerInvariant()),
        new("Description", "Free text.", false, "Created from the sample file"),
        .. LevelColumns,
    ];

    public override string? KeyOf(ImportRowValues row)
    {
        if (ParentLevel is null)
        {
            return row.RequiredCode("Code");
        }
        var plainKey = $"{row.RequiredCode(ParentColumn)}/{row.RequiredCode("Code")}";
        var parentScope = row.OptionalCode(ParentScopeHeader);
        return parentScope is null ? plainKey : $"{parentScope}/{plainKey}";
    }

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var parentCodesById = await ReadParentCodesAsync(cancellationToken);
        var units = await ReadAllPagesAsync(
            search,
            includeInactive,
            pageRequest => organizationService.ListAsync(organizationLevel, null, pageRequest, cancellationToken));
        return units.Select(unit => (IReadOnlyList<string>)Row(
            [
                .. ParentLevel is null
                    ? Array.Empty<string?>()
                    : [unit.ParentId is { } parentId ? parentCodesById.GetValueOrDefault(parentId) : null],
                unit.Code,
                unit.Name,
                unit.Description,
                .. LevelCells(unit),
            ])).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _parentCodesById = await ReadParentCodesAsync(cancellationToken);
        _parentIdsByParentCode = _parentCodesById
            .GroupBy(parent => parent.Value, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(parent => parent.Key).ToList(), StringComparer.OrdinalIgnoreCase);
        var parentScopeCodesById = await ReadParentScopeCodesAsync(cancellationToken);
        _parentIdsByScopedCode = [];
        foreach (var (parentId, parentCode) in _parentCodesById)
        {
            if (parentScopeCodesById.TryGetValue(parentId, out var scopeCode))
            {
                _parentIdsByScopedCode[$"{scopeCode}/{parentCode}"] = parentId;
            }
        }
        var units = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(organizationLevel, null, pageRequest, cancellationToken));
        _existingUnitsByKey = new Dictionary<string, OrganizationUnitDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var unit in units)
        {
            if (ParentLevel is null)
            {
                _existingUnitsByKey.TryAdd(unit.Code, unit);
                continue;
            }
            if (unit.ParentId is not { } parentId || !_parentCodesById.TryGetValue(parentId, out var parentCode))
            {
                continue;
            }
            _existingUnitsByKey.TryAdd($"{parentCode}/{unit.Code}", unit);
            if (parentScopeCodesById.TryGetValue(parentId, out var scopeCode))
            {
                _existingUnitsByKey[$"{scopeCode}/{parentCode}/{unit.Code}"] = unit;
            }
        }
    }

    /// <summary>For each parent unit, the code of its own parent (empty for a company's children).</summary>
    private async Task<Dictionary<Guid, string>> ReadParentScopeCodesAsync(CancellationToken cancellationToken)
    {
        if (ParentLevel is not { } parentLevel || OrganizationLevels.ParentOf(parentLevel) is not { } grandparentLevel)
        {
            return [];
        }
        var grandparents = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(grandparentLevel, null, pageRequest, cancellationToken));
        var grandparentCodesById = grandparents.ToDictionary(unit => unit.Id, unit => unit.Code);
        var parents = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(parentLevel, null, pageRequest, cancellationToken));
        return parents
            .Where(parent => parent.ParentId is { } grandparentId && grandparentCodesById.ContainsKey(grandparentId))
            .ToDictionary(parent => parent.Id, parent => grandparentCodesById[parent.ParentId!.Value]);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        // The sample belongs to the first parent that exists, so it can be imported as it is.
        if (ParentLevel is null)
        {
            return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
        }
        var firstParentCode = _parentCodesById.Values.OrderBy(parentCode => parentCode).FirstOrDefault() ?? "";
        return Task.FromResult<IReadOnlyDictionary<string, string>>(
            new Dictionary<string, string> { [ParentColumn] = firstParentCode });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return Task.FromResult(_existingUnitsByKey.ContainsKey(key));
    }

    private async Task<Dictionary<Guid, string>> ReadParentCodesAsync(CancellationToken cancellationToken)
    {
        if (ParentLevel is not { } parentLevel)
        {
            return [];
        }
        var parents = await ReadAllPagesAsync(
            null, true, pageRequest => organizationService.ListAsync(parentLevel, null, pageRequest, cancellationToken));
        return parents.ToDictionary(parent => parent.Id, parent => parent.Code);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        Guid? parentId = null;
        var parentCode = "";
        if (ParentLevel is { } parentLevel)
        {
            parentCode = row.RequiredCode(ParentColumn);
            var parentScope = row.OptionalCode(ParentScopeHeader);
            if (parentScope is not null && _parentIdsByScopedCode.TryGetValue($"{parentScope}/{parentCode}", out var scopedParentId))
            {
                parentId = scopedParentId;
            }
            else
            {
                if (!_parentIdsByParentCode.TryGetValue(parentCode, out var parentIds))
                {
                    throw new DomainException($"Unknown {OrganizationLevels.DisplayName(parentLevel).ToLowerInvariant()} '{parentCode}'.");
                }
                if (parentIds.Count > 1)
                {
                    throw new DomainException($"{ParentColumn} '{parentCode}' is not unique; it exists more than once.");
                }
                parentId = parentIds[0];
            }
        }
        var code = row.RequiredCode("Code");
        var existingUnit = recordExists ? _existingUnitsByKey[KeyOf(row)!] : null;
        // An update starts from the stored record, so fields that are not in the sheet (such as a plant's business
        // unit or a machine's workstation) are kept.
        var request = existingUnit is null
            ? new OrganizationUnitRequest { Level = organizationLevel }
            : OrganizationUnitRequest.FromDto(existingUnit);
        request = request with
        {
            ParentId = parentId,
            Code = code,
            Name = row.RequiredText("Name"),
            Description = row.OptionalText("Description"),
        };
        request = ApplyLevelValues(request, row);
        if (existingUnit is not null)
        {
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

internal sealed class CompanyImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Company, organizationService)
{
    public override string Key => "companies";
    public override string Title => "Companies";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Legal name", "Registered company name.", true, "Sample Manufacturing Ltd"),
        new("Country code", "Two-letter ISO 3166 country code.", true, "DE"),
        new("Currency code", "Three-letter ISO 4217 currency code.", true, "EUR"),
        new("Time zone", "Time zone id, for example Europe/Berlin or UTC.", true, "UTC"),
        new("Default culture", "Language and region, for example en-US.", false, "en-US"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.LegalName;
        yield return unit.CountryCode;
        yield return unit.CurrencyCode;
        yield return unit.TimeZoneId;
        yield return unit.DefaultCulture;
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with
        {
            LegalName = row.RequiredText("Legal name"),
            CountryCode = row.RequiredText("Country code"),
            CurrencyCode = row.RequiredText("Currency code"),
            TimeZoneId = row.RequiredText("Time zone"),
            DefaultCulture = row.OptionalText("Default culture") ?? "en-US",
        };
    }
}

internal sealed class BusinessUnitImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.BusinessUnit, organizationService)
{
    public override string Key => "business-units";
    public override string Title => "Business units";
    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } = [];
    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit) => [];
    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row) => request;
}

internal sealed class PlantImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Plant, organizationService)
{
    private readonly IOrganizationService _organizationService = organizationService;
    private Dictionary<string, Guid> _businessUnitIdsByCode = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<Guid, string> _businessUnitCodesById = [];

    public override string Key => "plants";
    public override string Title => "Plants";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("City", "City of the plant.", false, "Stuttgart"),
        new("Address", "Street address.", false, "1 Sample Street"),
        new("Country code", "Two-letter country code. Empty = the company's country.", false, ""),
        new("Time zone", "Time zone id. Empty = the company's time zone.", false, ""),
        new("Currency code", "Three-letter currency code. Empty = the company's currency.", false, ""),
        new("Industry", "One of: " + string.Join(", ", Enum.GetNames<IndustryType>()) + ".", false, "General"),
        new("Business unit code", "Code of the business unit that owns the plant. Empty = none.", false, ""),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        await LoadBusinessUnitsAsync(cancellationToken);
        return await base.ExportRowsAsync(search, includeInactive, cancellationToken);
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        await base.PrepareAsync(cancellationToken);
        await LoadBusinessUnitsAsync(cancellationToken);
    }

    private async Task LoadBusinessUnitsAsync(CancellationToken cancellationToken)
    {
        var businessUnits = await ReadAllPagesAsync(
            null, true, pageRequest => _organizationService.ListAsync(OrganizationLevel.BusinessUnit, null, pageRequest, cancellationToken));
        _businessUnitCodesById = businessUnits.ToDictionary(unit => unit.Id, unit => unit.Code);
        _businessUnitIdsByCode = businessUnits
            .GroupBy(unit => unit.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Id, StringComparer.OrdinalIgnoreCase);
    }

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.City;
        yield return unit.Address;
        yield return unit.CountryCode;
        yield return unit.TimeZoneId;
        yield return unit.CurrencyCode;
        yield return unit.Industry?.ToString();
        yield return unit.BusinessUnitId is { } businessUnitId ? _businessUnitCodesById.GetValueOrDefault(businessUnitId) : null;
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        var businessUnitCode = row.OptionalText("Business unit code");
        // An empty cell keeps the business unit the plant has already.
        var businessUnitId = request.BusinessUnitId;
        if (businessUnitCode is not null)
        {
            if (!_businessUnitIdsByCode.TryGetValue(businessUnitCode, out var foundBusinessUnitId))
            {
                throw new DomainException($"Unknown business unit '{businessUnitCode}'.");
            }
            businessUnitId = foundBusinessUnitId;
        }
        return request with
        {
            City = row.OptionalText("City"),
            Address = row.OptionalText("Address"),
            CountryCode = row.OptionalText("Country code"),
            TimeZoneId = row.OptionalText("Time zone"),
            CurrencyCode = row.OptionalText("Currency code"),
            Industry = row.OptionalEnum<IndustryType>("Industry"),
            BusinessUnitId = businessUnitId,
        };
    }
}

internal sealed class FactoryImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Factory, organizationService)
{
    public override string Key => "factories";
    public override string Title => "Factories";
    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } = [];
    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit) => [];
    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row) => request;
}

internal sealed class DepartmentImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Department, organizationService)
{
    public override string Key => "departments";
    public override string Title => "Departments";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Cost center", "Cost center code.", false, "CC-200"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.CostCenter;
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with { CostCenter = row.OptionalText("Cost center") };
    }
}

internal sealed class ProductionAreaImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.ProductionArea, organizationService)
{
    public override string Key => "production-areas";
    public override string Title => "Production areas";
    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } = [];
    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit) => [];
    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row) => request;
}

internal sealed class ProductionLineImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.ProductionLine, organizationService)
{
    public override string Key => "production-lines";
    public override string Title => "Production lines";

    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } =
    [
        new("Manufacturing mode", "One of: " + string.Join(", ", Enum.GetNames<ManufacturingMode>()) + ".", false, "Discrete"),
        new("Takt time seconds", "Seconds between finished units at the line's pace.", false, "60"),
    ];

    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit)
    {
        yield return unit.Mode?.ToString();
        yield return unit.TaktTimeSeconds is { } taktTime ? Number(taktTime) : null;
    }

    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row)
    {
        return request with
        {
            Mode = row.OptionalEnum<ManufacturingMode>("Manufacturing mode"),
            TaktTimeSeconds = row.OptionalText("Takt time seconds") is null ? null : row.OptionalDecimal("Takt time seconds"),
        };
    }
}

internal sealed class WorkstationImportDefinition(IOrganizationService organizationService)
    : OrganizationLevelImportDefinition(OrganizationLevel.Workstation, organizationService)
{
    public override string Key => "workstations";
    public override string Title => "Workstations";
    protected override IReadOnlyList<SpreadsheetColumn> LevelColumns { get; } = [];
    protected override IEnumerable<string?> LevelCells(OrganizationUnitDto unit) => [];
    protected override OrganizationUnitRequest ApplyLevelValues(OrganizationUnitRequest request, ImportRowValues row) => request;
}
