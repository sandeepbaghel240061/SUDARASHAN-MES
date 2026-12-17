using MES.Domain.Organization;

namespace MES.Application.Organization;

/// <summary>
/// One shape for every level of the organization hierarchy. Level-specific attributes are
/// optional and only meaningful for their level (see <see cref="OrganizationLevel"/>).
/// </summary>
public sealed record OrganizationUnitDto
{
    public Guid Id { get; init; }
    public OrganizationLevel Level { get; init; }
    public Guid? ParentId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public Guid Version { get; init; }

    // Company
    public string? LegalName { get; init; }
    public string? DefaultCulture { get; init; }
    // Company / Plant
    public string? CountryCode { get; init; }
    public string? CurrencyCode { get; init; }
    public string? TimeZoneId { get; init; }
    // Plant
    public Guid? BusinessUnitId { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public IndustryType? Industry { get; init; }
    // Department / Work center
    public string? CostCenter { get; init; }
    // Production line
    public ManufacturingMode? Mode { get; init; }
    public decimal? TaktTimeSeconds { get; init; }
    // Work center
    public decimal? CapacityPerHour { get; init; }
    // Machine
    public Guid? WorkstationId { get; init; }
    public string? MachineType { get; init; }
    public string? Manufacturer { get; init; }
    public string? Model { get; init; }
    public string? SerialNumber { get; init; }
    public DateOnly? CommissionedOn { get; init; }
    // Warehouse
    public WarehouseType? WarehouseType { get; init; }
    // Storage location
    public Guid? ParentLocationId { get; init; }
    public StorageLocationType? StorageLocationType { get; init; }
    public bool? IsBlocked { get; init; }
}

/// <summary>Create/update request. Level, parent and code are fixed after creation.</summary>
public sealed record OrganizationUnitRequest
{
    public OrganizationLevel Level { get; init; }
    /// <summary>Required for every level except Company.</summary>
    public Guid? ParentId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    /// <summary>Row version from the last read; required for updates.</summary>
    public Guid? Version { get; init; }

    public string? LegalName { get; init; }
    public string? DefaultCulture { get; init; }
    public string? CountryCode { get; init; }
    public string? CurrencyCode { get; init; }
    public string? TimeZoneId { get; init; }
    public Guid? BusinessUnitId { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public IndustryType? Industry { get; init; }
    public string? CostCenter { get; init; }
    public ManufacturingMode? Mode { get; init; }
    public decimal? TaktTimeSeconds { get; init; }
    public decimal? CapacityPerHour { get; init; }
    public Guid? WorkstationId { get; init; }
    public string? MachineType { get; init; }
    public string? Manufacturer { get; init; }
    public string? Model { get; init; }
    public string? SerialNumber { get; init; }
    public DateOnly? CommissionedOn { get; init; }
    public WarehouseType? WarehouseType { get; init; }
    public Guid? ParentLocationId { get; init; }
    public StorageLocationType? StorageLocationType { get; init; }
    public bool? IsBlocked { get; init; }

    public static OrganizationUnitRequest FromDto(OrganizationUnitDto organizationUnitDto)
    {
        return new()
        {
            Level = organizationUnitDto.Level,
            ParentId = organizationUnitDto.ParentId,
            Code = organizationUnitDto.Code,
            Name = organizationUnitDto.Name,
            Description = organizationUnitDto.Description,
            Version = organizationUnitDto.Version,
            LegalName = organizationUnitDto.LegalName,
            DefaultCulture = organizationUnitDto.DefaultCulture,
            CountryCode = organizationUnitDto.CountryCode,
            CurrencyCode = organizationUnitDto.CurrencyCode,
            TimeZoneId = organizationUnitDto.TimeZoneId,
            BusinessUnitId = organizationUnitDto.BusinessUnitId,
            Address = organizationUnitDto.Address,
            City = organizationUnitDto.City,
            Industry = organizationUnitDto.Industry,
            CostCenter = organizationUnitDto.CostCenter,
            Mode = organizationUnitDto.Mode,
            TaktTimeSeconds = organizationUnitDto.TaktTimeSeconds,
            CapacityPerHour = organizationUnitDto.CapacityPerHour,
            WorkstationId = organizationUnitDto.WorkstationId,
            MachineType = organizationUnitDto.MachineType,
            Manufacturer = organizationUnitDto.Manufacturer,
            Model = organizationUnitDto.Model,
            SerialNumber = organizationUnitDto.SerialNumber,
            CommissionedOn = organizationUnitDto.CommissionedOn,
            WarehouseType = organizationUnitDto.WarehouseType,
            ParentLocationId = organizationUnitDto.ParentLocationId,
            StorageLocationType = organizationUnitDto.StorageLocationType,
            IsBlocked = organizationUnitDto.IsBlocked,
        };
    }
}

public sealed record OrganizationNode(
    Guid Id,
    OrganizationLevel Level,
    string Code,
    string Name,
    bool IsActive,
    IReadOnlyList<OrganizationNode> Children);

public static class OrganizationLevels
{
    /// <summary>Which level is the structural parent of each level (null = root).</summary>
    public static OrganizationLevel? ParentOf(OrganizationLevel level)
    {
        return level switch
        {
            OrganizationLevel.Company => null,
            OrganizationLevel.BusinessUnit => OrganizationLevel.Company,
            OrganizationLevel.Plant => OrganizationLevel.Company,
            OrganizationLevel.Factory => OrganizationLevel.Plant,
            OrganizationLevel.Department => OrganizationLevel.Plant,
            OrganizationLevel.Warehouse => OrganizationLevel.Plant,
            OrganizationLevel.ProductionArea => OrganizationLevel.Factory,
            OrganizationLevel.ProductionLine => OrganizationLevel.ProductionArea,
            OrganizationLevel.WorkCenter => OrganizationLevel.ProductionLine,
            OrganizationLevel.Workstation => OrganizationLevel.WorkCenter,
            OrganizationLevel.Machine => OrganizationLevel.WorkCenter,
            OrganizationLevel.StorageLocation => OrganizationLevel.Warehouse,
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }

    /// <summary>Levels that can be created directly under a given level.</summary>
    public static IReadOnlyList<OrganizationLevel> ChildrenOf(OrganizationLevel level)
    {
        return Enum
            .GetValues<OrganizationLevel>()
            .Where(organizationLevel => ParentOf(organizationLevel) == level)
            .ToList();
    }

    /// <summary>URL segment used by the REST API, e.g. "production-lines".</summary>
    public static string RouteSegment(OrganizationLevel level)
    {
        return level switch
        {
            OrganizationLevel.Company => "companies",
            OrganizationLevel.BusinessUnit => "business-units",
            OrganizationLevel.Plant => "plants",
            OrganizationLevel.Factory => "factories",
            OrganizationLevel.Department => "departments",
            OrganizationLevel.ProductionArea => "production-areas",
            OrganizationLevel.ProductionLine => "production-lines",
            OrganizationLevel.WorkCenter => "work-centers",
            OrganizationLevel.Workstation => "workstations",
            OrganizationLevel.Machine => "machines",
            OrganizationLevel.Warehouse => "warehouses",
            OrganizationLevel.StorageLocation => "storage-locations",
            _ => throw new ArgumentOutOfRangeException(nameof(level)),
        };
    }

    public static bool TryParseRoute(string segment, out OrganizationLevel level)
    {
        foreach (var organizationLevel in Enum.GetValues<OrganizationLevel>())
        {
            if (string.Equals(RouteSegment(organizationLevel), segment, StringComparison.OrdinalIgnoreCase))
            {
                level = organizationLevel;
                return true;
            }
        }
        level = default;
        return false;
    }

    public static string DisplayName(OrganizationLevel level)
    {
        return level switch
        {
            OrganizationLevel.BusinessUnit => "Business unit",
            OrganizationLevel.ProductionArea => "Production area",
            OrganizationLevel.ProductionLine => "Production line",
            OrganizationLevel.WorkCenter => "Work center",
            OrganizationLevel.StorageLocation => "Storage location",
            _ => level.ToString(),
        };
    }
}
