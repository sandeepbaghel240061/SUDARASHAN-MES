using MES.Domain.Common;

namespace MES.Domain.Organization;

public class Company : OrganizationUnit
{
    private Company() { }

    public Company(
        string code,
        string name,
        string? description,
        string legalName,
        string countryCode,
        string currencyCode,
        string timeZoneId,
        string defaultCulture)
    {
        SetIdentity(code, name, description);
        Update(name, description, legalName, countryCode, currencyCode, timeZoneId, defaultCulture);
    }

    public string LegalName { get; private set; } = default!;
    public string CountryCode { get; private set; } = default!;
    public string CurrencyCode { get; private set; } = default!;
    public string TimeZoneId { get; private set; } = default!;
    public string DefaultCulture { get; private set; } = "en-US";

    public override OrganizationLevel Level => OrganizationLevel.Company;
    public override Guid? ParentId => null;

    public void Update(
        string name,
        string? description,
        string legalName,
        string countryCode,
        string currencyCode,
        string timeZoneId,
        string defaultCulture)
    {
        Rename(name, description);
        LegalName = Guard.Required(legalName, "Legal name");
        var country = Guard.Required(countryCode, "Country", 2).ToUpperInvariant();
        if (country.Length != 2)
        {
            throw new DomainException("Country must be a 2-letter ISO 3166 code.");
        }
        CountryCode = country;
        CurrencyCode = Guard.CurrencyCode(currencyCode);
        TimeZoneId = Guard.TimeZone(timeZoneId);
        DefaultCulture = Guard.Required(defaultCulture, "Culture", 10);
    }
}

public class BusinessUnit : OrganizationUnit
{
    private BusinessUnit() { }

    public BusinessUnit(Guid companyId, string code, string name, string? description)
    {
        CompanyId = companyId;
        SetIdentity(code, name, description);
    }

    public Guid CompanyId { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.BusinessUnit;
    public override Guid? ParentId => CompanyId;
}

public class Plant : OrganizationUnit
{
    private Plant() { }

    public Plant(
        Guid companyId,
        Guid? businessUnitId,
        string code,
        string name,
        string? description,
        string timeZoneId,
        string? currencyCode,
        string? address,
        string? city,
        string countryCode,
        IndustryType industry)
    {
        CompanyId = companyId;
        SetIdentity(code, name, description);
        Update(businessUnitId, name, description, timeZoneId, currencyCode, address, city, countryCode, industry);
    }

    public Guid CompanyId { get; private set; }
    public Guid? BusinessUnitId { get; private set; }
    public string TimeZoneId { get; private set; } = default!;
    /// <summary>Overrides the company currency when set.</summary>
    public string? CurrencyCode { get; private set; }
    public string? Address { get; private set; }
    public string? City { get; private set; }
    public string CountryCode { get; private set; } = default!;
    public IndustryType Industry { get; private set; }

    public override OrganizationLevel Level => OrganizationLevel.Plant;
    public override Guid? ParentId => CompanyId;

    public void Update(
        Guid? businessUnitId,
        string name,
        string? description,
        string timeZoneId,
        string? currencyCode,
        string? address,
        string? city,
        string countryCode,
        IndustryType industry)
    {
        Rename(name, description);
        BusinessUnitId = businessUnitId;
        TimeZoneId = Guard.TimeZone(timeZoneId);
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? null : Guard.CurrencyCode(currencyCode);
        Address = Guard.Optional(address, "Address", 300);
        City = Guard.Optional(city, "City", 100);
        var country = Guard.Required(countryCode, "Country", 2).ToUpperInvariant();
        if (country.Length != 2)
        {
            throw new DomainException("Country must be a 2-letter ISO 3166 code.");
        }
        CountryCode = country;
        Industry = industry;
    }
}

public class Factory : OrganizationUnit
{
    private Factory() { }

    public Factory(Guid plantId, string code, string name, string? description)
    {
        PlantId = plantId;
        SetIdentity(code, name, description);
    }

    public Guid PlantId { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.Factory;
    public override Guid? ParentId => PlantId;
}

public class Department : OrganizationUnit
{
    private Department() { }

    public Department(Guid plantId, string code, string name, string? description, string? costCenter)
    {
        PlantId = plantId;
        SetIdentity(code, name, description);
        CostCenter = Guard.Optional(costCenter, "Cost center", 50);
    }

    public Guid PlantId { get; private set; }
    public string? CostCenter { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.Department;
    public override Guid? ParentId => PlantId;

    public void Update(string name, string? description, string? costCenter)
    {
        Rename(name, description);
        CostCenter = Guard.Optional(costCenter, "Cost center", 50);
    }
}

public class ProductionArea : OrganizationUnit
{
    private ProductionArea() { }

    public ProductionArea(Guid factoryId, string code, string name, string? description)
    {
        FactoryId = factoryId;
        SetIdentity(code, name, description);
    }

    public Guid FactoryId { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.ProductionArea;
    public override Guid? ParentId => FactoryId;
}

public class ProductionLine : OrganizationUnit
{
    private ProductionLine() { }

    public ProductionLine(
        Guid productionAreaId,
        string code,
        string name,
        string? description,
        ManufacturingMode mode,
        decimal? taktTimeSeconds)
    {
        ProductionAreaId = productionAreaId;
        SetIdentity(code, name, description);
        Update(name, description, mode, taktTimeSeconds);
    }

    public Guid ProductionAreaId { get; private set; }
    public ManufacturingMode Mode { get; private set; }
    public decimal? TaktTimeSeconds { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.ProductionLine;
    public override Guid? ParentId => ProductionAreaId;

    public void Update(string name, string? description, ManufacturingMode mode, decimal? taktTimeSeconds)
    {
        Rename(name, description);
        Mode = mode;
        TaktTimeSeconds = taktTimeSeconds is null ? null : Guard.Positive(taktTimeSeconds.Value, "Takt time");
    }
}

public class WorkCenter : OrganizationUnit
{
    private WorkCenter() { }

    public WorkCenter(
        Guid productionLineId,
        string code,
        string name,
        string? description,
        decimal? capacityPerHour,
        string? costCenter)
    {
        ProductionLineId = productionLineId;
        SetIdentity(code, name, description);
        Update(name, description, capacityPerHour, costCenter);
    }

    public Guid ProductionLineId { get; private set; }
    public decimal? CapacityPerHour { get; private set; }
    public string? CostCenter { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.WorkCenter;
    public override Guid? ParentId => ProductionLineId;

    public void Update(string name, string? description, decimal? capacityPerHour, string? costCenter)
    {
        Rename(name, description);
        CapacityPerHour = capacityPerHour is null ? null : Guard.Positive(capacityPerHour.Value, "Capacity");
        CostCenter = Guard.Optional(costCenter, "Cost center", 50);
    }
}

public class Workstation : OrganizationUnit
{
    private Workstation() { }

    public Workstation(Guid workCenterId, string code, string name, string? description)
    {
        WorkCenterId = workCenterId;
        SetIdentity(code, name, description);
    }

    public Guid WorkCenterId { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.Workstation;
    public override Guid? ParentId => WorkCenterId;
}

public class Machine : OrganizationUnit
{
    private Machine() { }

    public Machine(
        Guid workCenterId,
        Guid? workstationId,
        string code,
        string name,
        string? description,
        string? machineType,
        string? manufacturer,
        string? model,
        string? serialNumber,
        DateOnly? commissionedOn)
    {
        WorkCenterId = workCenterId;
        SetIdentity(code, name, description);
        Update(workstationId, name, description, machineType, manufacturer, model, serialNumber, commissionedOn);
    }

    public Guid WorkCenterId { get; private set; }
    public Guid? WorkstationId { get; private set; }
    public string? MachineType { get; private set; }
    public string? Manufacturer { get; private set; }
    public string? Model { get; private set; }
    public string? SerialNumber { get; private set; }
    public DateOnly? CommissionedOn { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.Machine;
    public override Guid? ParentId => WorkCenterId;

    public void Update(
        Guid? workstationId,
        string name,
        string? description,
        string? machineType,
        string? manufacturer,
        string? model,
        string? serialNumber,
        DateOnly? commissionedOn)
    {
        Rename(name, description);
        WorkstationId = workstationId;
        MachineType = Guard.Optional(machineType, "Machine type", 100);
        Manufacturer = Guard.Optional(manufacturer, "Manufacturer", 100);
        Model = Guard.Optional(model, "Model", 100);
        SerialNumber = Guard.Optional(serialNumber, "Serial number", 100);
        CommissionedOn = commissionedOn;
    }
}

public enum WarehouseType
{
    RawMaterial = 1,
    WorkInProcess = 2,
    FinishedGoods = 3,
    Quarantine = 4,
    Spares = 5,
    General = 6,
}

public class Warehouse : OrganizationUnit
{
    private Warehouse() { }

    public Warehouse(Guid plantId, string code, string name, string? description, WarehouseType type)
    {
        PlantId = plantId;
        SetIdentity(code, name, description);
        Type = type;
    }

    public Guid PlantId { get; private set; }
    public WarehouseType Type { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.Warehouse;
    public override Guid? ParentId => PlantId;

    public void Update(string name, string? description, WarehouseType type)
    {
        Rename(name, description);
        Type = type;
    }
}

public enum StorageLocationType
{
    Zone = 1,
    Aisle = 2,
    Rack = 3,
    Shelf = 4,
    Bin = 5,
    Staging = 6,
    LineSide = 7,
}

public class StorageLocation : OrganizationUnit
{
    private StorageLocation() { }

    public StorageLocation(
        Guid warehouseId,
        Guid? parentLocationId,
        string code,
        string name,
        string? description,
        StorageLocationType type,
        bool isBlocked)
    {
        WarehouseId = warehouseId;
        ParentLocationId = parentLocationId;
        SetIdentity(code, name, description);
        Type = type;
        IsBlocked = isBlocked;
    }

    public Guid WarehouseId { get; private set; }
    /// <summary>Optional nesting (zone, aisle, rack, bin) inside the same warehouse.</summary>
    public Guid? ParentLocationId { get; private set; }
    public StorageLocationType Type { get; private set; }
    public bool IsBlocked { get; private set; }
    public override OrganizationLevel Level => OrganizationLevel.StorageLocation;
    public override Guid? ParentId => WarehouseId;

    public void Update(
        Guid? parentLocationId,
        string name,
        string? description,
        StorageLocationType type,
        bool isBlocked)
    {
        if (parentLocationId == Id)
        {
            throw new DomainException("A storage location cannot be its own parent.");
        }
        ParentLocationId = parentLocationId;
        Rename(name, description);
        Type = type;
        IsBlocked = isBlocked;
    }
}
