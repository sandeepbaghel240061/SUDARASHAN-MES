using MES.Domain.Common;

namespace MES.Domain.MasterData;

public enum UomCategory
{
    Count = 1,
    Mass = 2,
    Length = 3,
    Area = 4,
    Volume = 5,
    Time = 6,
    Temperature = 7,
    Energy = 8,
    Other = 99,
}

public class UnitOfMeasure : TenantEntity
{
    private UnitOfMeasure() { }

    public UnitOfMeasure(string code, string name, UomCategory category, int decimalPlaces)
    {
        Code = Guard.Code(code);
        Category = category;
        Update(name, decimalPlaces);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public UomCategory Category { get; private set; }
    /// <summary>Precision used when rounding quantities expressed in this unit.</summary>
    public int DecimalPlaces { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void Update(string name, int decimalPlaces)
    {
        Name = Guard.Required(name, "Name", 100);
        if (decimalPlaces is < 0 or > 6)
        {
            throw new DomainException("Decimal places must be between 0 and 6.");
        }
        DecimalPlaces = decimalPlaces;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}

/// <summary>quantity(To) = quantity(From) * Factor. The inverse direction is derived.</summary>
public class UomConversion : TenantEntity
{
    private UomConversion() { }

    public UomConversion(Guid fromUomId, Guid toUomId, decimal factor)
    {
        if (fromUomId == toUomId)
        {
            throw new DomainException("A unit cannot be converted to itself.");
        }
        FromUomId = fromUomId;
        ToUomId = toUomId;
        SetFactor(factor);
    }

    public Guid FromUomId { get; private set; }
    public Guid ToUomId { get; private set; }
    public decimal Factor { get; private set; }

    public void SetFactor(decimal factor) => Factor = Guard.Positive(factor, "Conversion factor");
}
