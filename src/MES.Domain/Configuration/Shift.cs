using MES.Domain.Common;

namespace MES.Domain.Configuration;

[Flags]
public enum WorkDays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    All = Weekdays | Saturday | Sunday,
}

/// <summary>A shift pattern for a plant, expressed in the plant's local time. May cross midnight.</summary>
public class ShiftDefinition : TenantEntity
{
    private ShiftDefinition() { }

    public ShiftDefinition(
        Guid plantId,
        string code,
        string name,
        TimeOnly startTime,
        TimeOnly endTime,
        int breakMinutes,
        WorkDays workDays)
    {
        PlantId = plantId;
        Code = Guard.Code(code);
        Update(name, startTime, endTime, breakMinutes, workDays);
    }

    public Guid PlantId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int BreakMinutes { get; private set; }
    public WorkDays WorkDays { get; private set; }
    public bool IsActive { get; private set; } = true;

    public bool CrossesMidnight => EndTime <= StartTime;

    public TimeSpan Duration => CrossesMidnight
        ? TimeSpan.FromDays(1) - (StartTime - EndTime)
        : EndTime - StartTime;

    public TimeSpan NetWorkingTime => Duration - TimeSpan.FromMinutes(BreakMinutes);

    public void Update(string name, TimeOnly startTime, TimeOnly endTime, int breakMinutes, WorkDays workDays)
    {
        Name = Guard.Required(name, "Name", 100);
        if (startTime == endTime)
        {
            throw new DomainException("Shift start and end cannot be the same time.");
        }
        if (workDays == WorkDays.None)
        {
            throw new DomainException("Select at least one working day.");
        }
        StartTime = startTime;
        EndTime = endTime;
        WorkDays = workDays;
        if (breakMinutes < 0)
        {
            throw new DomainException("Break minutes cannot be negative.");
        }
        if (TimeSpan.FromMinutes(breakMinutes) >= Duration)
        {
            throw new DomainException("Breaks must be shorter than the shift.");
        }
        BreakMinutes = breakMinutes;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// If the local time falls inside the shift's time window, returns the local date that
    /// occurrence started on (shifts crossing midnight belong to the day they started).
    /// Working days are not considered; see <see cref="GetProductionDate"/>.
    /// </summary>
    public DateOnly? GetOccurrenceDate(DateTime localTime)
    {
        var time = TimeOnly.FromDateTime(localTime);
        var date = DateOnly.FromDateTime(localTime);
        if (!CrossesMidnight)
        {
            return time >= StartTime && time < EndTime ? date : null;
        }
        if (time >= StartTime)
        {
            return date;
        }
        if (time < EndTime)
        {
            return date.AddDays(-1);
        }
        return null;
    }

    /// <summary>Occurrence date, but only when the shift's pattern runs on that weekday.</summary>
    public DateOnly? GetProductionDate(DateTime localTime)
    {
        var date = GetOccurrenceDate(localTime);
        return date is not null && RunsOn(date.Value.DayOfWeek) ? date : null;
    }

    public bool RunsOn(DayOfWeek day) => WorkDays.HasFlag(ToFlag(day));

    public static WorkDays ToFlag(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => WorkDays.Monday,
            DayOfWeek.Tuesday => WorkDays.Tuesday,
            DayOfWeek.Wednesday => WorkDays.Wednesday,
            DayOfWeek.Thursday => WorkDays.Thursday,
            DayOfWeek.Friday => WorkDays.Friday,
            DayOfWeek.Saturday => WorkDays.Saturday,
            _ => WorkDays.Sunday,
        };
    }
}
