using MES.Domain.Common;

namespace MES.Domain.Configuration;

public enum CalendarDayType
{
    /// <summary>No production (public holiday).</summary>
    Holiday = 1,
    /// <summary>Planned shutdown, e.g. maintenance week.</summary>
    Shutdown = 2,
    /// <summary>A normally non-working day that is worked.</summary>
    ExtraWorkingDay = 3,
}

/// <summary>A plant's working calendar: exceptions on top of the shift patterns.</summary>
public class ProductionCalendar : TenantEntity
{
    private readonly List<CalendarException> _exceptions = [];

    private ProductionCalendar() { }

    public ProductionCalendar(Guid plantId, string code, string name, string? description)
    {
        PlantId = plantId;
        Code = Guard.Code(code);
        Update(name, description);
    }

    public Guid PlantId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public IReadOnlyCollection<CalendarException> Exceptions => _exceptions;

    public void Update(string name, string? description)
    {
        Name = Guard.Required(name, "Name", 100);
        Description = Guard.Optional(description, "Description", 500);
    }

    public CalendarException AddException(DateOnly date, CalendarDayType type, string? reason)
    {
        if (_exceptions.Any(calendarException => calendarException.Date == date))
        {
            throw new DomainException($"{date:yyyy-MM-dd} already has a calendar exception.");
        }
        var exception = new CalendarException(Id, date, type, reason);
        _exceptions.Add(exception);
        return exception;
    }

    public void RemoveException(DateOnly date)
    {
        var existing = _exceptions.FirstOrDefault(calendarException => calendarException.Date == date)
            ?? throw new DomainException($"{date:yyyy-MM-dd} has no calendar exception.");
        _exceptions.Remove(existing);
    }

    /// <summary>Is the shift worked on this production date, considering calendar exceptions?</summary>
    public bool IsWorked(ShiftDefinition shift, DateOnly productionDate)
    {
        var exception = _exceptions.FirstOrDefault(calendarException => calendarException.Date == productionDate);
        return exception?.Type switch
        {
            CalendarDayType.Holiday or CalendarDayType.Shutdown => false,
            CalendarDayType.ExtraWorkingDay => true,
            _ => shift.RunsOn(productionDate.DayOfWeek),
        };
    }
}

public class CalendarException : Entity
{
    private CalendarException() { }

    internal CalendarException(Guid calendarId, DateOnly date, CalendarDayType type, string? reason)
    {
        CalendarId = calendarId;
        Date = date;
        Type = type;
        Reason = Guard.Optional(reason, "Reason", 200);
    }

    public Guid CalendarId { get; private set; }
    public DateOnly Date { get; private set; }
    public CalendarDayType Type { get; private set; }
    public string? Reason { get; private set; }
}
