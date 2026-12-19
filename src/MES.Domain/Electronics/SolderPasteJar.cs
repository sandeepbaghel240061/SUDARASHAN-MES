using MES.Domain.Common;

namespace MES.Domain.Electronics;

/// <summary>
/// A jar or cartridge of solder paste. Paste is kept in the refrigerator, must warm up before it is opened, and has
/// a limited time out of the refrigerator and on the stencil. The rules (hours) are set per jar so they can follow
/// the data sheet of the paste. Status: Refrigerated → Thawing → InUse → Consumed or Discarded. Paste that was taken
/// out of the refrigerator is never put back.
/// </summary>
public class SolderPasteJar : TenantEntity
{
    public const decimal DefaultMinimumThawHours = 4m;
    public const decimal DefaultMaximumOutOfRefrigeratorHours = 72m;
    public const decimal DefaultMaximumUseHours = 24m;

    private SolderPasteJar() { }

    public SolderPasteJar(
        string code,
        Guid? materialId,
        Guid? materialLotId,
        string? supplierLotNumber,
        DateOnly expiryDate,
        decimal minimumThawHours,
        decimal maximumOutOfRefrigeratorHours,
        decimal maximumUseHours,
        string? storageLocation)
    {
        Code = Guard.Code(code, "Jar code");
        MaterialId = materialId;
        MaterialLotId = materialLotId;
        SupplierLotNumber = Guard.Optional(supplierLotNumber, "Supplier lot", 100);
        ExpiryDate = expiryDate;
        MinimumThawHours = Guard.NonNegative(minimumThawHours, "Minimum thaw time");
        MaximumOutOfRefrigeratorHours = Guard.Positive(maximumOutOfRefrigeratorHours, "Maximum time out of the refrigerator");
        MaximumUseHours = Guard.Positive(maximumUseHours, "Maximum use time");
        if (MinimumThawHours >= MaximumOutOfRefrigeratorHours)
        {
            throw new DomainException("The thaw time must be shorter than the time allowed out of the refrigerator.");
        }
        StorageLocation = Guard.Optional(storageLocation, "Storage location", 100);
        Status = SolderPasteStatus.Refrigerated;
    }

    public string Code { get; private set; } = default!;
    public Guid? MaterialId { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public string? SupplierLotNumber { get; private set; }
    public DateOnly ExpiryDate { get; private set; }
    public decimal MinimumThawHours { get; private set; }
    public decimal MaximumOutOfRefrigeratorHours { get; private set; }
    public decimal MaximumUseHours { get; private set; }
    public string? StorageLocation { get; private set; }
    public SolderPasteStatus Status { get; private set; }
    public DateTimeOffset? ThawStartedAtUtc { get; private set; }
    public DateTimeOffset? OpenedAtUtc { get; private set; }
    public string? OpenedBy { get; private set; }

    /// <summary>The machine or stencil line the paste was loaded on (free text, for example "SMT-1 printer").</summary>
    public string? UsedOn { get; private set; }
    public string? EndReason { get; private set; }

    public bool IsFinished => Status is SolderPasteStatus.Consumed or SolderPasteStatus.Discarded;

    /// <summary>The time the paste may be opened: thaw start plus the minimum thaw time.</summary>
    public DateTimeOffset? ReadyAtUtc => ThawStartedAtUtc?.AddHours((double)MinimumThawHours);

    /// <summary>The time the paste must be discarded because of the time out of the refrigerator.</summary>
    public DateTimeOffset? OutOfRefrigeratorLimitAtUtc => ThawStartedAtUtc?.AddHours((double)MaximumOutOfRefrigeratorHours);

    public DateTimeOffset? UseLimitAtUtc => OpenedAtUtc?.AddHours((double)MaximumUseHours);

    /// <summary>The earliest time at which the paste becomes unusable (null while it is in the refrigerator).</summary>
    public DateTimeOffset? MustBeUsedBeforeUtc
    {
        get
        {
            var limits = new[] { OutOfRefrigeratorLimitAtUtc, UseLimitAtUtc }.Where(limit => limit is not null).ToList();
            return limits.Count == 0 ? null : limits.Min();
        }
    }

    public bool IsExpired(DateTimeOffset now)
    {
        return DateOnly.FromDateTime(now.UtcDateTime) > ExpiryDate;
    }

    /// <summary>Why the paste cannot be used (or thawed) now, or null when it can.</summary>
    public string? ReasonNotUsable(DateTimeOffset now)
    {
        if (IsFinished)
        {
            return $"The jar is {Status}.";
        }
        if (IsExpired(now))
        {
            return $"The paste expired on {ExpiryDate:yyyy-MM-dd}.";
        }
        if (MustBeUsedBeforeUtc is { } limit && now > limit)
        {
            return "The allowed time out of the refrigerator or on the stencil is over.";
        }
        return null;
    }

    public void StartThaw(DateTimeOffset now)
    {
        if (Status != SolderPasteStatus.Refrigerated)
        {
            throw new DomainException($"Jar {Code} is {Status} and cannot be taken out of the refrigerator.");
        }
        if (ReasonNotUsable(now) is { } reason)
        {
            throw new DomainException($"Jar {Code} cannot be used: {reason}");
        }
        Status = SolderPasteStatus.Thawing;
        ThawStartedAtUtc = now;
        StorageLocation = "Room temperature";
    }

    /// <summary>Opens the jar and loads it on the printer. Only possible after the minimum thaw time.</summary>
    public void Open(DateTimeOffset now, string actor, string? usedOn)
    {
        if (Status != SolderPasteStatus.Thawing)
        {
            throw new DomainException(
                Status == SolderPasteStatus.Refrigerated
                    ? $"Jar {Code} is still in the refrigerator; start the thaw first."
                    : $"Jar {Code} is {Status} and cannot be opened.");
        }
        if (ReasonNotUsable(now) is { } reason)
        {
            throw new DomainException($"Jar {Code} cannot be used: {reason}");
        }
        if (now < ReadyAtUtc)
        {
            var minutesLeft = Math.Ceiling((ReadyAtUtc.Value - now).TotalMinutes);
            throw new DomainException($"Jar {Code} must warm up for {MinimumThawHours} hours; {minutesLeft} minutes remain.");
        }
        Status = SolderPasteStatus.InUse;
        OpenedAtUtc = now;
        OpenedBy = Guard.Required(actor, "User", 256);
        UsedOn = Guard.Optional(usedOn, "Used on", 200);
    }

    /// <summary>Confirms the paste may be printed now. Throws when it may not, and says why.</summary>
    public void EnsureUsable(DateTimeOffset now)
    {
        if (Status != SolderPasteStatus.InUse)
        {
            throw new DomainException($"Jar {Code} is {Status}; open it before printing.");
        }
        if (ReasonNotUsable(now) is { } reason)
        {
            throw new DomainException($"Jar {Code} cannot be used: {reason}");
        }
    }

    public void Consume()
    {
        if (Status != SolderPasteStatus.InUse)
        {
            throw new DomainException($"Jar {Code} is {Status}; only a jar in use can be marked used up.");
        }
        Status = SolderPasteStatus.Consumed;
    }

    public void Discard(string reason)
    {
        if (IsFinished)
        {
            throw new DomainException($"Jar {Code} is already {Status}.");
        }
        EndReason = Guard.Required(reason, "Reason");
        Status = SolderPasteStatus.Discarded;
    }
}
