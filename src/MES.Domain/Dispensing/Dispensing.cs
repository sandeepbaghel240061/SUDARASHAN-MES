using MES.Domain.Common;

namespace MES.Domain.Dispensing;

/// <summary>
/// A weighing scale used to dispense recipe ingredients. A scale may only be used while it is active and its
/// calibration is current, and nothing heavier than its capacity may be put on it.
/// </summary>
/// <summary>How the weight of a scale reaches the system.</summary>
public enum ScaleConnectionType
{
    /// <summary>The operator types the weight.</summary>
    Manual = 0,
    /// <summary>Network connection (a scale with an Ethernet port or a serial-to-Ethernet adapter).</summary>
    Tcp = 1,
    /// <summary>Serial port (RS-232) of the computer that runs the API.</summary>
    Serial = 2,
}

/// <summary>Text protocol of the scale.</summary>
public enum ScaleProtocol
{
    /// <summary>Mettler Toledo SICS: the system sends "SI" and the scale answers "S S 100.00 g" (S = stable, D = moving).</summary>
    Sics = 1,
    /// <summary>The scale sends a line by itself again and again, for example "ST,GS,   100.00 g" or "+  100.00 kg".</summary>
    Continuous = 2,
}

public class WeighingScale : TenantEntity
{
    private WeighingScale() { }

    public WeighingScale(
        string code,
        string name,
        string unitCode,
        decimal capacity,
        decimal resolution,
        int calibrationIntervalDays,
        string? location)
    {
        Code = Guard.Code(code, "Scale code");
        Name = Guard.Required(name, "Name", 200);
        UnitCode = Guard.Code(unitCode, "Unit");
        Capacity = Guard.Positive(capacity, "Capacity");
        Resolution = Guard.Positive(resolution, "Resolution");
        if (resolution > capacity)
        {
            throw new DomainException("The resolution cannot be larger than the capacity.");
        }
        if (calibrationIntervalDays is < 1 or > 3650)
        {
            throw new DomainException("The calibration interval must be between 1 and 3650 days.");
        }
        CalibrationIntervalDays = calibrationIntervalDays;
        Location = Guard.Optional(location, "Location", 200);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    /// <summary>Unit the scale shows, for example kg or g. It has to match the unit of the recipe.</summary>
    public string UnitCode { get; private set; } = default!;
    /// <summary>Largest gross weight the scale can carry.</summary>
    public decimal Capacity { get; private set; }
    /// <summary>Smallest step the scale shows, for example 0.01.</summary>
    public decimal Resolution { get; private set; }
    public int CalibrationIntervalDays { get; private set; }
    public DateTimeOffset? LastCalibratedAtUtc { get; private set; }
    public string? LastCalibratedBy { get; private set; }
    public string? Location { get; private set; }
    public bool IsActive { get; private set; }
    public ScaleConnectionType ConnectionType { get; private set; }
    /// <summary>Host name or IP address (network) or port name such as COM3 or /dev/ttyUSB0 (serial).</summary>
    public string? ConnectionAddress { get; private set; }
    public int? ConnectionPort { get; private set; }
    public int? BaudRate { get; private set; }
    public ScaleProtocol Protocol { get; private set; } = ScaleProtocol.Sics;

    public void ConfigureConnection(ScaleConnectionType connectionType, string? address, int? port, int? baudRate, ScaleProtocol protocol)
    {
        if (connectionType == ScaleConnectionType.Manual)
        {
            ConnectionType = connectionType;
            ConnectionAddress = null;
            ConnectionPort = null;
            BaudRate = null;
            Protocol = protocol;
            return;
        }
        var cleanedAddress = Guard.Required(address, "Address", 200);
        if (connectionType == ScaleConnectionType.Tcp)
        {
            if (port is null or < 1 or > 65535)
            {
                throw new DomainException("A network scale needs a port between 1 and 65535.");
            }
            ConnectionPort = port;
            BaudRate = null;
        }
        else
        {
            if (baudRate is null or < 300 or > 115200)
            {
                throw new DomainException("A serial scale needs a baud rate between 300 and 115200.");
            }
            BaudRate = baudRate;
            ConnectionPort = null;
        }
        ConnectionType = connectionType;
        ConnectionAddress = cleanedAddress;
        Protocol = protocol;
    }

    public DateTimeOffset? CalibrationDueAtUtc =>
        LastCalibratedAtUtc?.AddDays(CalibrationIntervalDays);

    public bool IsCalibrationCurrent(DateTimeOffset now) =>
        CalibrationDueAtUtc is { } due && due >= now;

    public void Calibrate(DateTimeOffset now, string actor)
    {
        LastCalibratedAtUtc = now;
        LastCalibratedBy = actor;
    }

    public void Deactivate() => IsActive = false;

    public void EnsureUsable(DateTimeOffset now)
    {
        if (!IsActive)
        {
            throw new DomainException($"Scale {Code} is switched off.");
        }
        if (LastCalibratedAtUtc is null)
        {
            throw new DomainException($"Scale {Code} has never been calibrated.");
        }
        if (!IsCalibrationCurrent(now))
        {
            throw new DomainException($"The calibration of scale {Code} ran out on {CalibrationDueAtUtc:yyyy-MM-dd}; calibrate it first.");
        }
    }

    /// <summary>Net weight = gross - tare, rounded to what the scale can show.</summary>
    public decimal NetWeight(decimal grossWeight, decimal tareWeight)
    {
        if (tareWeight < 0)
        {
            throw new DomainException("The tare weight cannot be negative.");
        }
        if (grossWeight > Capacity)
        {
            throw new DomainException($"{grossWeight:0.####} {UnitCode} is more than the capacity of scale {Code} ({Capacity:0.####} {UnitCode}).");
        }
        var net = grossWeight - tareWeight;
        if (net <= 0)
        {
            throw new DomainException("The gross weight must be more than the tare weight.");
        }
        return Math.Round(net / Resolution, MidpointRounding.AwayFromZero) * Resolution;
    }
}

/// <summary>
/// One weighing of one ingredient of a batch (one container). An ingredient can be dispensed in several weighings
/// of the same lot. A second person confirms every weighing.
/// </summary>
public class DispensingRecord : TenantEntity
{
    private DispensingRecord() { }

    public DispensingRecord(
        Guid batchId,
        string batchNumber,
        Guid batchIngredientId,
        string materialCode,
        Guid scaleId,
        string scaleCode,
        string lotNumber,
        decimal tareWeight,
        decimal grossWeight,
        decimal netQuantity,
        string weighedBy,
        DateTimeOffset weighedAtUtc)
    {
        BatchId = batchId;
        BatchNumber = batchNumber;
        BatchIngredientId = batchIngredientId;
        MaterialCode = materialCode;
        ScaleId = scaleId;
        ScaleCode = scaleCode;
        LotNumber = Guard.Code(lotNumber, "Lot number");
        TareWeight = tareWeight;
        GrossWeight = grossWeight;
        NetQuantity = Guard.Positive(netQuantity, "Net quantity");
        WeighedBy = weighedBy;
        WeighedAtUtc = weighedAtUtc;
    }

    public Guid BatchId { get; private set; }
    public string BatchNumber { get; private set; } = default!;
    public Guid BatchIngredientId { get; private set; }
    public string MaterialCode { get; private set; } = default!;
    public Guid ScaleId { get; private set; }
    public string ScaleCode { get; private set; } = default!;
    public string LotNumber { get; private set; } = default!;
    public decimal TareWeight { get; private set; }
    public decimal GrossWeight { get; private set; }
    public decimal NetQuantity { get; private set; }
    public string WeighedBy { get; private set; } = default!;
    public DateTimeOffset WeighedAtUtc { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }

    public bool IsVerified => VerifiedBy is not null;

    /// <summary>Four-eyes confirmation: the person who weighed cannot confirm the weighing.</summary>
    public void Verify(string verifier, DateTimeOffset now)
    {
        if (IsVerified)
        {
            throw new DomainException("This weighing is already confirmed.");
        }
        if (string.Equals(verifier, WeighedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("A weighing must be confirmed by someone else than the person who weighed.");
        }
        VerifiedBy = verifier;
        VerifiedAtUtc = now;
    }
}
