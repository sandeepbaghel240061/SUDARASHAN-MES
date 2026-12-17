using MES.Domain.Common;
using MES.Domain.Organization;

namespace MES.Domain.MasterData;

public enum MaterialType
{
    RawMaterial = 1,
    Component = 2,
    SemiFinished = 3,
    FinishedGood = 4,
    Packaging = 5,
    Consumable = 6,
    SparePart = 7,
}

public enum MaterialStatus
{
    Draft = 1,
    Active = 2,
    Blocked = 3,
    Obsolete = 4,
}

public class ProductFamily : TenantEntity
{
    private ProductFamily() { }

    public ProductFamily(string code, string name, string? description, IndustryType industry)
    {
        Code = Guard.Code(code);
        Update(name, description, industry);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public IndustryType Industry { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(string name, string? description, IndustryType industry)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Industry = industry;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}

/// <summary>
/// Material master. Components are materials of type <see cref="MaterialType.Component"/>.
/// Status transitions: Draft -> Active -> Blocked/Obsolete; Blocked -> Active; Obsolete is final.
/// </summary>
public class Material : TenantEntity
{
    private Material() { }

    public Material(
        string code,
        string name,
        string? description,
        MaterialType type,
        Guid baseUomId,
        Guid? productFamilyId,
        bool isLotControlled,
        bool isSerialControlled,
        int? shelfLifeDays,
        string? erpReference)
    {
        Code = Guard.Code(code, "Material number");
        Status = MaterialStatus.Draft;
        Update(
            name,
            description,
            type,
            baseUomId,
            productFamilyId,
            isLotControlled,
            isSerialControlled,
            shelfLifeDays,
            erpReference);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public MaterialType Type { get; private set; }
    public Guid BaseUomId { get; private set; }
    public Guid? ProductFamilyId { get; private set; }
    public bool IsLotControlled { get; private set; }
    public bool IsSerialControlled { get; private set; }
    public int? ShelfLifeDays { get; private set; }
    public string? ErpReference { get; private set; }
    public MaterialStatus Status { get; private set; }

    public void Update(string name, string? description, MaterialType type, Guid baseUomId, Guid? productFamilyId,
        bool isLotControlled, bool isSerialControlled, int? shelfLifeDays, string? erpReference)
    {
        if (Status == MaterialStatus.Obsolete)
        {
            throw new DomainException($"Material {Code} is obsolete and cannot be changed.");
        }
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        if (Status != MaterialStatus.Draft && BaseUomId != Guid.Empty && BaseUomId != baseUomId)
        {
            throw new DomainException("The base unit can only be changed while the material is in Draft.");
        }
        Type = type;
        BaseUomId = baseUomId;
        ProductFamilyId = productFamilyId;
        IsLotControlled = isLotControlled;
        IsSerialControlled = isSerialControlled;
        if (shelfLifeDays is <= 0)
        {
            throw new DomainException("Shelf life must be a positive number of days.");
        }
        ShelfLifeDays = shelfLifeDays;
        ErpReference = Guard.Optional(erpReference, "ERP reference", 50);
    }

    public void ChangeStatus(MaterialStatus target)
    {
        var allowed = (Status, target) switch
        {
            (MaterialStatus.Draft, MaterialStatus.Active) => true,
            (MaterialStatus.Draft, MaterialStatus.Obsolete) => true,
            (MaterialStatus.Active, MaterialStatus.Blocked) => true,
            (MaterialStatus.Active, MaterialStatus.Obsolete) => true,
            (MaterialStatus.Blocked, MaterialStatus.Active) => true,
            (MaterialStatus.Blocked, MaterialStatus.Obsolete) => true,
            _ => false,
        };
        if (!allowed)
        {
            throw new DomainException($"Material {Code} cannot move from {Status} to {target}.");
        }
        Status = target;
    }
}
