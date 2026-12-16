using MES.Domain.Common;

namespace MES.Domain.Organization;

/// <summary>Common shape of every node in the organization hierarchy.</summary>
public abstract class OrganizationUnit : TenantEntity
{
    public string Code { get; protected set; } = default!;
    public string Name { get; protected set; } = default!;
    public string? Description { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    protected void SetIdentity(string code, string name, string? description)
    {
        Code = Guard.Code(code);
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
    }

    public void Rename(string name, string? description)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    /// <summary>The level in the hierarchy, used for UI, configuration scope and audit.</summary>
    public abstract OrganizationLevel Level { get; }

    /// <summary>The parent node id, or null for a root.</summary>
    public abstract Guid? ParentId { get; }
}

public enum OrganizationLevel
{
    Company = 1,
    BusinessUnit = 2,
    Plant = 3,
    Factory = 4,
    Department = 5,
    ProductionArea = 6,
    ProductionLine = 7,
    WorkCenter = 8,
    Workstation = 9,
    Machine = 10,
    Warehouse = 11,
    StorageLocation = 12,
}

public enum ManufacturingMode
{
    Discrete = 1,
    Repetitive = 2,
    Process = 3,
    Batch = 4,
    Hybrid = 5,
}

public enum IndustryType
{
    General = 0,
    Automotive = 1,
    Pharmaceutical = 2,
    Electronics = 3,
    ProcessManufacturing = 4,
    IndustrialEquipment = 5,
    Aerospace = 6,
}
