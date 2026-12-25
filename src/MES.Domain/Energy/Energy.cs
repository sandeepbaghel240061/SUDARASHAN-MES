using MES.Domain.Common;

namespace MES.Domain.Energy;

public enum EnergyType
{
    Electricity = 1,
    NaturalGas = 2,
    Water = 3,
    CompressedAir = 4,
    Steam = 5,
    Other = 6,
}

/// <summary>
/// A meter for one kind of energy or utility (electricity, gas, water, compressed air, steam), optionally tied to an
/// equipment or production line. Readings are cumulative meter values; the consumption is the difference to the
/// previous reading.
/// </summary>
public class EnergyMeter : TenantEntity
{
    private EnergyMeter() { }

    public EnergyMeter(string code, string name, EnergyType energyType, string uomCode, string? equipmentCode, string? productionLineCode)
    {
        Code = Guard.Code(code, "Meter code");
        Name = Guard.Required(name, "Name", 200);
        EnergyType = energyType;
        UomCode = Guard.Required(uomCode, "Unit", 20).ToUpperInvariant();
        EquipmentCode = string.IsNullOrWhiteSpace(equipmentCode) ? null : Guard.Code(equipmentCode, "Equipment code");
        ProductionLineCode = string.IsNullOrWhiteSpace(productionLineCode) ? null : Guard.Code(productionLineCode, "Production line code");
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public EnergyType EnergyType { get; private set; }
    public string UomCode { get; private set; } = default!;
    public string? EquipmentCode { get; private set; }
    public string? ProductionLineCode { get; private set; }
    public bool IsActive { get; private set; }
    public decimal? LastReadingValue { get; private set; }
    public DateTimeOffset? LastReadingAtUtc { get; private set; }

    /// <summary>
    /// Records a cumulative meter value. The first reading is the baseline (consumption 0). A value below the
    /// previous one is only accepted when the meter was replaced; then the new value counts as the consumption since.
    /// </summary>
    public EnergyReading RecordReading(decimal readingValue, DateTimeOffset readingAtUtc, bool meterWasReplaced, string? productionOrderNumber, string? recordedBy)
    {
        if (!IsActive)
        {
            throw new DomainException($"Meter {Code} is inactive.");
        }
        if (readingValue < 0)
        {
            throw new DomainException("The reading cannot be negative.");
        }
        if (LastReadingAtUtc is { } lastAt && readingAtUtc <= lastAt)
        {
            throw new DomainException($"The reading must be later than the last reading of meter {Code} ({lastAt:u}).");
        }

        decimal consumption;
        if (LastReadingValue is not { } lastValue)
        {
            consumption = 0;
        }
        else if (meterWasReplaced)
        {
            consumption = readingValue;
        }
        else if (readingValue < lastValue)
        {
            throw new DomainException($"The reading {readingValue} is lower than the last reading {lastValue}. If the meter was replaced, say so.");
        }
        else
        {
            consumption = readingValue - lastValue;
        }

        LastReadingValue = readingValue;
        LastReadingAtUtc = readingAtUtc;
        var orderNumber = string.IsNullOrWhiteSpace(productionOrderNumber) ? null : productionOrderNumber.Trim().ToUpperInvariant();
        return new EnergyReading(Id, readingAtUtc, readingValue, consumption, meterWasReplaced, orderNumber, recordedBy);
    }

    public void Deactivate() => IsActive = false;
}

/// <summary>One meter reading with the consumption since the previous reading.</summary>
public class EnergyReading : TenantEntity
{
    private EnergyReading() { }

    internal EnergyReading(Guid meterId, DateTimeOffset readingAtUtc, decimal readingValue, decimal consumption, bool meterWasReplaced, string? productionOrderNumber, string? recordedBy)
    {
        MeterId = meterId;
        ReadingAtUtc = readingAtUtc;
        ReadingValue = readingValue;
        Consumption = consumption;
        MeterWasReplaced = meterWasReplaced;
        ProductionOrderNumber = productionOrderNumber;
        RecordedBy = recordedBy;
    }

    public Guid MeterId { get; private set; }
    public DateTimeOffset ReadingAtUtc { get; private set; }
    public decimal ReadingValue { get; private set; }
    public decimal Consumption { get; private set; }
    public bool MeterWasReplaced { get; private set; }

    /// <summary>The production order the consumption is charged to, when known.</summary>
    public string? ProductionOrderNumber { get; private set; }
    public string? RecordedBy { get; private set; }
}

/// <summary>Kilograms of CO2 equivalent per unit of an energy type, valid from a date; the latest valid factor applies.</summary>
public class EmissionFactor : TenantEntity
{
    private EmissionFactor() { }

    public EmissionFactor(EnergyType energyType, string uomCode, decimal kilogramsCo2PerUnit, DateTimeOffset validFromUtc, string? source)
    {
        EnergyType = energyType;
        UomCode = Guard.Required(uomCode, "Unit", 20).ToUpperInvariant();
        if (kilogramsCo2PerUnit < 0 || kilogramsCo2PerUnit > 100_000)
        {
            throw new DomainException("The emission factor must be between 0 and 100000 kg CO2e per unit.");
        }
        KilogramsCo2PerUnit = kilogramsCo2PerUnit;
        ValidFromUtc = validFromUtc;
        Source = Guard.Optional(source, "Source", 200);
    }

    public EnergyType EnergyType { get; private set; }
    public string UomCode { get; private set; } = default!;
    public decimal KilogramsCo2PerUnit { get; private set; }
    public DateTimeOffset ValidFromUtc { get; private set; }
    public string? Source { get; private set; }
}
