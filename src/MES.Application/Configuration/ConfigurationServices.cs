using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Configuration;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Configuration;

public sealed record ParameterDto(Guid Id, string Key, ConfigurationScope Scope, Guid? ScopeId, ParameterDataType DataType, string Value, string? Description, Guid Version);
public sealed record ParameterRequest(string Key, ConfigurationScope Scope, Guid? ScopeId, ParameterDataType DataType, string Value, string? Description, Guid? Version = null);
public sealed record ResolvedParameter(string Key, string Value, ParameterDataType DataType, ConfigurationScope ResolvedFrom, Guid? ScopeId);

public sealed record ShiftDto(Guid Id, Guid PlantId, string Code, string Name, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, WorkDays WorkDays, bool IsActive, double NetWorkingHours, Guid Version);
public sealed record ShiftRequest(Guid PlantId, string Code, string Name, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, WorkDays WorkDays, Guid? Version = null);
public sealed record CurrentShiftDto(Guid PlantId, string PlantTimeZone, DateTime PlantLocalTime, ShiftDto? Shift, DateOnly? ProductionDate, string? Reason);

public sealed record CalendarDto(Guid Id, Guid PlantId, string Code, string Name, string? Description, IReadOnlyList<CalendarExceptionDto> Exceptions, Guid Version);
public sealed record CalendarExceptionDto(DateOnly Date, CalendarDayType Type, string? Reason);
public sealed record CalendarRequest(Guid PlantId, string Code, string Name, string? Description, Guid? Version = null);

public interface IConfigurationService
{
    Task<PagedResult<ParameterDto>> ListParametersAsync(ConfigurationScope? scope, Guid? scopeId, PageRequest page, CancellationToken ct = default);
    Task<ParameterDto> CreateParameterAsync(ParameterRequest request, CancellationToken ct = default);
    Task<ParameterDto> UpdateParameterAsync(Guid id, ParameterRequest request, CancellationToken ct = default);
    Task DeleteParameterAsync(Guid id, CancellationToken ct = default);
    /// <summary>Resolve a key for a scope, falling back through the hierarchy to Global.</summary>
    Task<ResolvedParameter?> ResolveAsync(string key, ConfigurationScope scope, Guid? scopeId, CancellationToken ct = default);

    Task<IReadOnlyList<ShiftDto>> ListShiftsAsync(Guid plantId, CancellationToken ct = default);
    Task<ShiftDto> CreateShiftAsync(ShiftRequest request, CancellationToken ct = default);
    Task<ShiftDto> UpdateShiftAsync(Guid id, ShiftRequest request, CancellationToken ct = default);
    Task<ShiftDto> SetShiftActiveAsync(Guid id, bool active, CancellationToken ct = default);
    Task<CurrentShiftDto> GetCurrentShiftAsync(Guid plantId, DateTimeOffset? atUtc, CancellationToken ct = default);

    Task<IReadOnlyList<CalendarDto>> ListCalendarsAsync(Guid plantId, CancellationToken ct = default);
    Task<CalendarDto> CreateCalendarAsync(CalendarRequest request, CancellationToken ct = default);
    Task<CalendarDto> UpdateCalendarAsync(Guid id, CalendarRequest request, CancellationToken ct = default);
    Task<CalendarDto> AddCalendarExceptionAsync(Guid calendarId, CalendarExceptionDto exception, CancellationToken ct = default);
    Task<CalendarDto> RemoveCalendarExceptionAsync(Guid calendarId, DateOnly date, CancellationToken ct = default);
}

/// <summary>Pure resolution logic, separated for unit testing.</summary>
public static class ConfigurationResolution
{
    /// <summary>
    /// Picks the most specific parameter for a scope chain ordered from most specific to Global.
    /// </summary>
    public static ConfigurationParameter? PickMostSpecific(IEnumerable<ConfigurationParameter> candidates, IReadOnlyList<(ConfigurationScope Scope, Guid? Id)> chain)
    {
        var list = candidates.ToList();
        foreach (var (scope, id) in chain)
        {
            var match = list.FirstOrDefault(p => p.Scope == scope && p.ScopeId == id);
            if (match is not null) return match;
        }
        return null;
    }
}

internal sealed class ConfigurationService(IApplicationDbContext db, IAccessGuard guard, IClock clock) : IConfigurationService
{
    // ---- parameters --------------------------------------------------------------------------

    public async Task<PagedResult<ParameterDto>> ListParametersAsync(ConfigurationScope? scope, Guid? scopeId, PageRequest page, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, ct);
        var q = db.ConfigurationParameters.AsNoTracking();
        if (scope is { } s) q = q.Where(p => p.Scope == s);
        if (scopeId is { } id) q = q.Where(p => p.ScopeId == id);
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            q = q.Where(p => EF.Functions.Like(p.Key.ToUpper(), pattern, "\\"));
        }
        return await q.OrderBy(p => p.Key).ThenBy(p => p.Scope)
            .Select(p => new ParameterDto(p.Id, p.Key, p.Scope, p.ScopeId, p.DataType, p.Value, p.Description, p.Version))
            .ToPagedAsync(page, ct);
    }

    public async Task<ParameterDto> CreateParameterAsync(ParameterRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var p = new ConfigurationParameter(r.Key, r.Scope, r.ScopeId, r.DataType, r.Value, r.Description);
        if (r.ScopeId is { } sid && !await ScopeExistsAsync(r.Scope, sid, ct))
            throw new ValidationFailedException(nameof(r.ScopeId), $"No {r.Scope} with that id exists.");
        if (await db.ConfigurationParameters.AnyAsync(x => x.Key == p.Key && x.Scope == p.Scope && x.ScopeId == p.ScopeId, ct))
            throw new ConflictException($"Parameter '{p.Key}' is already defined for this {p.Scope} scope.");
        // A key has one data type everywhere, so overrides cannot change its meaning.
        var existingType = await db.ConfigurationParameters.Where(x => x.Key == p.Key).Select(x => (ParameterDataType?)x.DataType).FirstOrDefaultAsync(ct);
        if (existingType is { } t && t != p.DataType)
            throw new ConflictException($"Parameter '{p.Key}' is already defined as {t}.");
        db.ConfigurationParameters.Add(p);
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    public async Task<ParameterDto> UpdateParameterAsync(Guid id, ParameterRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var p = await db.ConfigurationParameters.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Parameter", id);
        if (r.Version is { } v) db.ExpectVersion(p, v);
        p.Update(r.Value, r.Description);
        await db.SaveChangesAsync(ct);
        return Map(p);
    }

    public async Task DeleteParameterAsync(Guid id, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var p = await db.ConfigurationParameters.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Parameter", id);
        db.ConfigurationParameters.Remove(p);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ResolvedParameter?> ResolveAsync(string key, ConfigurationScope scope, Guid? scopeId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, ct);
        var normalized = ConfigurationParameter.NormalizeKey(key);
        var chain = await BuildScopeChainAsync(scope, scopeId, ct);
        var candidates = await db.ConfigurationParameters.AsNoTracking().Where(p => p.Key == normalized).ToListAsync(ct);
        var match = ConfigurationResolution.PickMostSpecific(candidates, chain);
        return match is null ? null : new ResolvedParameter(match.Key, match.Value, match.DataType, match.Scope, match.ScopeId);
    }

    /// <summary>Builds [(scope,id) most specific ... Global] by walking up the organization hierarchy.</summary>
    private async Task<List<(ConfigurationScope, Guid?)>> BuildScopeChainAsync(ConfigurationScope scope, Guid? scopeId, CancellationToken ct)
    {
        var chain = new List<(ConfigurationScope, Guid?)>();
        Guid? machine = null, workCenter = null, line = null, factory = null, plant = null;
        switch (scope)
        {
            case ConfigurationScope.Machine: machine = scopeId; break;
            case ConfigurationScope.WorkCenter: workCenter = scopeId; break;
            case ConfigurationScope.ProductionLine: line = scopeId; break;
            case ConfigurationScope.Factory: factory = scopeId; break;
            case ConfigurationScope.Plant: plant = scopeId; break;
        }
        if (machine is { } m)
        {
            chain.Add((ConfigurationScope.Machine, m));
            workCenter = await db.Machines.AsNoTracking().Where(x => x.Id == m).Select(x => (Guid?)x.WorkCenterId).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Machine", m);
        }
        if (workCenter is { } wc)
        {
            chain.Add((ConfigurationScope.WorkCenter, wc));
            line = await db.WorkCenters.AsNoTracking().Where(x => x.Id == wc).Select(x => (Guid?)x.ProductionLineId).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Work center", wc);
        }
        if (line is { } l)
        {
            chain.Add((ConfigurationScope.ProductionLine, l));
            var area = await db.ProductionLines.AsNoTracking().Where(x => x.Id == l).Select(x => (Guid?)x.ProductionAreaId).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Production line", l);
            factory = await db.ProductionAreas.AsNoTracking().Where(x => x.Id == area).Select(x => (Guid?)x.FactoryId).FirstOrDefaultAsync(ct);
        }
        if (factory is { } f)
        {
            chain.Add((ConfigurationScope.Factory, f));
            plant = await db.Factories.AsNoTracking().Where(x => x.Id == f).Select(x => (Guid?)x.PlantId).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Factory", f);
        }
        if (plant is { } p) chain.Add((ConfigurationScope.Plant, p));
        chain.Add((ConfigurationScope.Global, null));
        return chain;
    }

    private Task<bool> ScopeExistsAsync(ConfigurationScope scope, Guid id, CancellationToken ct) => scope switch
    {
        ConfigurationScope.Plant => db.Plants.AnyAsync(x => x.Id == id, ct),
        ConfigurationScope.Factory => db.Factories.AnyAsync(x => x.Id == id, ct),
        ConfigurationScope.ProductionLine => db.ProductionLines.AnyAsync(x => x.Id == id, ct),
        ConfigurationScope.WorkCenter => db.WorkCenters.AnyAsync(x => x.Id == id, ct),
        ConfigurationScope.Machine => db.Machines.AnyAsync(x => x.Id == id, ct),
        _ => Task.FromResult(false),
    };

    private static ParameterDto Map(ConfigurationParameter p) => new(p.Id, p.Key, p.Scope, p.ScopeId, p.DataType, p.Value, p.Description, p.Version);

    // ---- shifts ------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ShiftDto>> ListShiftsAsync(Guid plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, ct);
        var shifts = await db.Shifts.AsNoTracking().Where(s => s.PlantId == plantId).OrderBy(s => s.StartTime).ToListAsync(ct);
        return shifts.Select(Map).ToList();
    }

    public async Task<ShiftDto> CreateShiftAsync(ShiftRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        if (!await db.Plants.AnyAsync(p => p.Id == r.PlantId, ct)) throw new NotFoundException("Plant", r.PlantId);
        var shift = new ShiftDefinition(r.PlantId, r.Code, r.Name, r.StartTime, r.EndTime, r.BreakMinutes, r.WorkDays);
        if (await db.Shifts.AnyAsync(s => s.PlantId == r.PlantId && s.Code == shift.Code, ct))
            throw new ConflictException($"Shift {shift.Code} already exists in this plant.");
        await EnsureNoOverlapAsync(shift, ct);
        db.Shifts.Add(shift);
        await db.SaveChangesAsync(ct);
        return Map(shift);
    }

    public async Task<ShiftDto> UpdateShiftAsync(Guid id, ShiftRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var shift = await db.Shifts.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Shift", id);
        if (r.Version is { } v) db.ExpectVersion(shift, v);
        shift.Update(r.Name, r.StartTime, r.EndTime, r.BreakMinutes, r.WorkDays);
        if (shift.IsActive) await EnsureNoOverlapAsync(shift, ct);
        await db.SaveChangesAsync(ct);
        return Map(shift);
    }

    public async Task<ShiftDto> SetShiftActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var shift = await db.Shifts.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Shift", id);
        if (active) { await EnsureNoOverlapAsync(shift, ct); shift.Activate(); } else shift.Deactivate();
        await db.SaveChangesAsync(ct);
        return Map(shift);
    }

    /// <summary>Two active shifts of the same plant may not cover the same minute on the same day.</summary>
    private async Task EnsureNoOverlapAsync(ShiftDefinition shift, CancellationToken ct)
    {
        var others = await db.Shifts.AsNoTracking().Where(s => s.PlantId == shift.PlantId && s.Id != shift.Id && s.IsActive).ToListAsync(ct);
        var clash = others.FirstOrDefault(o => ShiftOverlap.Overlaps(shift, o));
        if (clash is not null) throw new ConflictException($"Shift {shift.Code} overlaps shift {clash.Code}.");
    }

    public async Task<CurrentShiftDto> GetCurrentShiftAsync(Guid plantId, DateTimeOffset? atUtc, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, ct);
        var plant = await db.Plants.AsNoTracking().FirstOrDefaultAsync(p => p.Id == plantId, ct) ?? throw new NotFoundException("Plant", plantId);
        var tz = TimeZoneInfo.FindSystemTimeZoneById(plant.TimeZoneId);
        var local = TimeZoneInfo.ConvertTime(atUtc ?? clock.UtcNow, tz).DateTime;
        var shifts = await db.Shifts.AsNoTracking().Where(s => s.PlantId == plantId && s.IsActive).ToListAsync(ct);
        var calendar = await db.Calendars.AsNoTracking().Include(c => c.Exceptions).Where(c => c.PlantId == plantId).OrderBy(c => c.Code).FirstOrDefaultAsync(ct);

        foreach (var shift in shifts)
        {
            var date = shift.GetOccurrenceDate(local);
            if (date is null) continue;
            var worked = calendar?.IsWorked(shift, date.Value) ?? shift.RunsOn(date.Value.DayOfWeek);
            if (worked) return new CurrentShiftDto(plantId, plant.TimeZoneId, local, Map(shift), date, null);
            var reason = calendar?.Exceptions.FirstOrDefault(e => e.Date == date)?.Type.ToString() ?? "Non-working day";
            return new CurrentShiftDto(plantId, plant.TimeZoneId, local, null, date, reason);
        }
        return new CurrentShiftDto(plantId, plant.TimeZoneId, local, null, null, shifts.Count == 0 ? "No shifts defined" : "Between shifts");
    }

    private static ShiftDto Map(ShiftDefinition s) => new(s.Id, s.PlantId, s.Code, s.Name, s.StartTime, s.EndTime, s.BreakMinutes, s.WorkDays, s.IsActive, Math.Round(s.NetWorkingTime.TotalHours, 2), s.Version);

    // ---- calendars ---------------------------------------------------------------------------

    public async Task<IReadOnlyList<CalendarDto>> ListCalendarsAsync(Guid plantId, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, ct);
        var list = await db.Calendars.AsNoTracking().Include(c => c.Exceptions).Where(c => c.PlantId == plantId).OrderBy(c => c.Code).ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<CalendarDto> CreateCalendarAsync(CalendarRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        if (!await db.Plants.AnyAsync(p => p.Id == r.PlantId, ct)) throw new NotFoundException("Plant", r.PlantId);
        var cal = new ProductionCalendar(r.PlantId, r.Code, r.Name, r.Description);
        if (await db.Calendars.AnyAsync(c => c.PlantId == r.PlantId && c.Code == cal.Code, ct))
            throw new ConflictException($"Calendar {cal.Code} already exists in this plant.");
        db.Calendars.Add(cal);
        await db.SaveChangesAsync(ct);
        return Map(cal);
    }

    public async Task<CalendarDto> UpdateCalendarAsync(Guid id, CalendarRequest r, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var cal = await LoadCalendarAsync(id, ct);
        if (r.Version is { } v) db.ExpectVersion(cal, v);
        cal.Update(r.Name, r.Description);
        await db.SaveChangesAsync(ct);
        return Map(cal);
    }

    public async Task<CalendarDto> AddCalendarExceptionAsync(Guid calendarId, CalendarExceptionDto e, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var cal = await LoadCalendarAsync(calendarId, ct);
        cal.AddException(e.Date, e.Type, e.Reason);
        await db.SaveChangesAsync(ct);
        return Map(cal);
    }

    public async Task<CalendarDto> RemoveCalendarExceptionAsync(Guid calendarId, DateOnly date, CancellationToken ct = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, ct);
        var cal = await LoadCalendarAsync(calendarId, ct);
        cal.RemoveException(date);
        await db.SaveChangesAsync(ct);
        return Map(cal);
    }

    private async Task<ProductionCalendar> LoadCalendarAsync(Guid id, CancellationToken ct)
        => await db.Calendars.Include(c => c.Exceptions).FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Calendar", id);

    private static CalendarDto Map(ProductionCalendar c) => new(c.Id, c.PlantId, c.Code, c.Name, c.Description,
        c.Exceptions.OrderBy(e => e.Date).Select(e => new CalendarExceptionDto(e.Date, e.Type, e.Reason)).ToList(), c.Version);
}

/// <summary>Overlap check between weekly shift patterns, done minute-by-minute over one week.</summary>
public static class ShiftOverlap
{
    public static bool Overlaps(ShiftDefinition a, ShiftDefinition b)
    {
        var minutesA = WeekMinutes(a);
        return WeekMinutes(b).Any(minutesA.Contains);
    }

    private static HashSet<int> WeekMinutes(ShiftDefinition s)
    {
        const int week = 7 * 24 * 60;
        var set = new HashSet<int>();
        var duration = (int)s.Duration.TotalMinutes;
        var start = s.StartTime.Hour * 60 + s.StartTime.Minute;
        for (var day = 0; day < 7; day++)
        {
            // day 0 = Monday
            var dow = (DayOfWeek)((day + 1) % 7);
            if (!s.RunsOn(dow)) continue;
            for (var m = 0; m < duration; m++) set.Add((day * 1440 + start + m) % week);
        }
        return set;
    }
}
