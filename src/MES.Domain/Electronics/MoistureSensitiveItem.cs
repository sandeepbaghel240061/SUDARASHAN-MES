using MES.Domain.Common;

namespace MES.Domain.Electronics;

/// <summary>Floor life rules of moisture sensitive components (J-STD-033).</summary>
public static class MoistureRules
{
    /// <summary>Shortest allowed bake that resets the floor life. Longer bakes are needed for thick packages.</summary>
    public const decimal MinimumBakeHours = 8;

    /// <summary>
    /// Hours the package may stay outside the dry bag at factory conditions (30 °C, 60 % RH). Level 1 has no limit
    /// (null). Level 6 has no fixed value: the time printed on the bag label applies.
    /// </summary>
    public static decimal? FloorLifeHoursOf(MoistureSensitivityLevel level)
    {
        return level switch
        {
            MoistureSensitivityLevel.Level1 => null,
            MoistureSensitivityLevel.Level2 => 365m * 24m,
            MoistureSensitivityLevel.Level2A => 4m * 7m * 24m,
            MoistureSensitivityLevel.Level3 => 168m,
            MoistureSensitivityLevel.Level4 => 72m,
            MoistureSensitivityLevel.Level5 => 48m,
            MoistureSensitivityLevel.Level5A => 24m,
            MoistureSensitivityLevel.Level6 => null,
            _ => null,
        };
    }
}

/// <summary>
/// A reel, tray or tube of moisture sensitive components. The floor life clock runs while the package is outside
/// its dry bag. When the accumulated exposure reaches the floor life of the level, the parts must be baked before
/// they are placed on a board (or scrapped). Status: Sealed ⇄ Exposed ⇄ DryStored, ending Consumed or Scrapped.
/// </summary>
public class MoistureSensitiveItem : TenantEntity
{
    private MoistureSensitiveItem() { }

    public MoistureSensitiveItem(
        string code,
        string name,
        Guid? materialId,
        Guid? materialLotId,
        MoistureSensitivityLevel level,
        decimal? labelFloorLifeHours,
        DateOnly? bagSealedExpiryDate,
        string? storageLocation)
    {
        Code = Guard.Code(code, "Reel or package code");
        Name = Guard.Required(name, "Name");
        MaterialId = materialId;
        MaterialLotId = materialLotId;
        MoistureLevel = level;
        LabelFloorLifeHours = ValidatedLabelHours(level, labelFloorLifeHours);
        BagSealedExpiryDate = bagSealedExpiryDate;
        StorageLocation = Guard.Optional(storageLocation, "Storage location", 100);
        Status = MoistureItemStatus.Sealed;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public Guid? MaterialId { get; private set; }
    public Guid? MaterialLotId { get; private set; }
    public MoistureSensitivityLevel MoistureLevel { get; private set; }

    /// <summary>The floor life printed on the bag label. Required for level 6, otherwise it may shorten the standard value.</summary>
    public decimal? LabelFloorLifeHours { get; private set; }

    /// <summary>The shelf life of the sealed bag (12 months from the seal date, normally).</summary>
    public DateOnly? BagSealedExpiryDate { get; private set; }

    public string? StorageLocation { get; private set; }
    public MoistureItemStatus Status { get; private set; }

    /// <summary>Hours of exposure counted before the current run (the run since <see cref="ExposureStartedAtUtc"/> is added).</summary>
    public decimal AccumulatedExposureHours { get; private set; }
    public DateTimeOffset? ExposureStartedAtUtc { get; private set; }
    public DateTimeOffset? LastBakedAtUtc { get; private set; }
    public int BakeCount { get; private set; }
    public string? Notes { get; private set; }

    /// <summary>Allowed hours out of the bag, or null when there is no limit.</summary>
    public decimal? FloorLifeHours
    {
        get
        {
            var standardHours = MoistureRules.FloorLifeHoursOf(MoistureLevel);
            if (LabelFloorLifeHours is { } labelHours)
            {
                return standardHours is { } standard ? Math.Min(standard, labelHours) : labelHours;
            }
            return standardHours;
        }
    }

    public bool IsFinished => Status is MoistureItemStatus.Scrapped or MoistureItemStatus.Consumed;

    public decimal ExposureHoursAt(DateTimeOffset now)
    {
        var runningHours = Status == MoistureItemStatus.Exposed && ExposureStartedAtUtc is { } startedAt
            ? (decimal)Math.Max(0, (now - startedAt).TotalHours)
            : 0m;
        return AccumulatedExposureHours + runningHours;
    }

    /// <summary>Hours of floor life left, or null when there is no limit. Never below zero.</summary>
    public decimal? RemainingHoursAt(DateTimeOffset now)
    {
        if (FloorLifeHours is not { } allowedHours)
        {
            return null;
        }
        return Math.Max(0m, allowedHours - ExposureHoursAt(now));
    }

    public bool IsOutOfFloorLife(DateTimeOffset now)
    {
        return RemainingHoursAt(now) is { } remaining && remaining <= 0m;
    }

    /// <summary>Why the package may not be placed on a board now, or null when it may.</summary>
    public string? ReasonNotUsable(DateTimeOffset now)
    {
        if (IsFinished)
        {
            return $"The package is {Status}.";
        }
        if (MoistureLevel == MoistureSensitivityLevel.Level6 && LastBakedAtUtc is null)
        {
            return "Level 6 parts must be baked before use.";
        }
        if (Status == MoistureItemStatus.Sealed && BagSealedExpiryDate is { } expiry && DateOnly.FromDateTime(now.UtcDateTime) > expiry)
        {
            return "The sealed bag is past its shelf life; bake the parts before use.";
        }
        if (IsOutOfFloorLife(now))
        {
            return "The floor life is used up; bake the parts or scrap them.";
        }
        return null;
    }

    /// <summary>Takes the package out of its bag (or out of the dry cabinet): the floor life clock starts.</summary>
    public void Expose(DateTimeOffset now)
    {
        if (Status is not (MoistureItemStatus.Sealed or MoistureItemStatus.DryStored))
        {
            throw new DomainException($"Package {Code} is {Status} and cannot be opened.");
        }
        if (MoistureLevel == MoistureSensitivityLevel.Level6 && LastBakedAtUtc is null)
        {
            throw new DomainException("Level 6 parts must be baked before the bag is opened.");
        }
        if (IsOutOfFloorLife(now))
        {
            throw new DomainException("The floor life is used up; bake the parts first.");
        }
        Status = MoistureItemStatus.Exposed;
        ExposureStartedAtUtc = now;
    }

    /// <summary>Puts the package into a dry cabinet or reseals it: the clock stops and the exposure so far is kept.</summary>
    public void StoreDry(DateTimeOffset now, string? storageLocation)
    {
        if (Status != MoistureItemStatus.Exposed)
        {
            throw new DomainException($"Package {Code} is {Status}; only an exposed package can be stored dry.");
        }
        AccumulatedExposureHours = ExposureHoursAt(now);
        ExposureStartedAtUtc = null;
        Status = MoistureItemStatus.DryStored;
        StorageLocation = Guard.Optional(storageLocation, "Storage location", 100) ?? StorageLocation;
    }

    /// <summary>A completed bake resets the floor life clock.</summary>
    public void Bake(DateTimeOffset now, decimal bakeHours, decimal? temperatureCelsius)
    {
        if (IsFinished)
        {
            throw new DomainException($"Package {Code} is {Status} and cannot be baked.");
        }
        if (bakeHours < MoistureRules.MinimumBakeHours)
        {
            throw new DomainException($"A bake shorter than {MoistureRules.MinimumBakeHours} hours does not reset the floor life.");
        }
        if (temperatureCelsius is { } temperature && temperature is < 40m or > 125m)
        {
            throw new DomainException("The bake temperature must be between 40 and 125 °C.");
        }
        AccumulatedExposureHours = 0m;
        ExposureStartedAtUtc = null;
        LastBakedAtUtc = now;
        BakeCount++;
        Status = MoistureItemStatus.DryStored;
    }

    /// <summary>
    /// Confirms the package may be placed now (call before feeding it to a line). Throws when it may not, and says why.
    /// </summary>
    public void EnsureUsable(DateTimeOffset now)
    {
        if (ReasonNotUsable(now) is { } reason)
        {
            throw new DomainException($"Package {Code} cannot be used: {reason}");
        }
        if (Status != MoistureItemStatus.Exposed)
        {
            throw new DomainException($"Package {Code} is {Status}; open it first so the floor life is counted.");
        }
    }

    public void Consume()
    {
        if (IsFinished)
        {
            throw new DomainException($"Package {Code} is already {Status}.");
        }
        Status = MoistureItemStatus.Consumed;
        ExposureStartedAtUtc = null;
    }

    public void Scrap(string reason)
    {
        if (IsFinished)
        {
            throw new DomainException($"Package {Code} is already {Status}.");
        }
        Notes = Guard.Required(reason, "Reason");
        Status = MoistureItemStatus.Scrapped;
        ExposureStartedAtUtc = null;
    }

    private static decimal? ValidatedLabelHours(MoistureSensitivityLevel level, decimal? labelFloorLifeHours)
    {
        if (level == MoistureSensitivityLevel.Level6 && labelFloorLifeHours is null)
        {
            throw new DomainException("Level 6 needs the floor life from the bag label.");
        }
        if (labelFloorLifeHours is { } hours)
        {
            Guard.Positive(hours, "Label floor life");
        }
        return labelFloorLifeHours;
    }
}
