using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Configuration;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Configuration;

public sealed record ParameterDto(
    Guid Id,
    string Key,
    ConfigurationScope Scope,
    Guid? ScopeId,
    ParameterDataType DataType,
    string Value,
    string? Description,
    Guid Version);
public sealed record ParameterRequest(
    string Key,
    ConfigurationScope Scope,
    Guid? ScopeId,
    ParameterDataType DataType,
    string Value,
    string? Description,
    Guid? Version = null);
public sealed record ResolvedParameter(
    string Key,
    string Value,
    ParameterDataType DataType,
    ConfigurationScope ResolvedFrom,
    Guid? ScopeId);

public sealed record ShiftDto(
    Guid Id,
    Guid PlantId,
    string Code,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    WorkDays WorkDays,
    bool IsActive,
    double NetWorkingHours,
    Guid Version);
public sealed record ShiftRequest(
    Guid PlantId,
    string Code,
    string Name,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int BreakMinutes,
    WorkDays WorkDays,
    Guid? Version = null);
public sealed record CurrentShiftDto(
    Guid PlantId,
    string PlantTimeZone,
    DateTime PlantLocalTime,
    ShiftDto? Shift,
    DateOnly? ProductionDate,
    string? Reason);

public sealed record CalendarDto(
    Guid Id,
    Guid PlantId,
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<CalendarExceptionDto> Exceptions,
    Guid Version);
public sealed record CalendarExceptionDto(DateOnly Date, CalendarDayType Type, string? Reason);
public sealed record CalendarRequest(Guid PlantId, string Code, string Name, string? Description, Guid? Version = null);

public interface IConfigurationService
{
    Task<PagedResult<ParameterDto>> ListParametersAsync(
        ConfigurationScope? scope,
        Guid? scopeId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<ParameterDto> CreateParameterAsync(ParameterRequest request, CancellationToken cancellationToken = default);

    Task<ParameterDto> UpdateParameterAsync(
        Guid id,
        ParameterRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteParameterAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Resolve a key for a scope, falling back through the hierarchy to Global.</summary>
    Task<ResolvedParameter?> ResolveAsync(
        string key,
        ConfigurationScope scope,
        Guid? scopeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ShiftDto>> ListShiftsAsync(Guid plantId, CancellationToken cancellationToken = default);
    Task<ShiftDto> CreateShiftAsync(ShiftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> UpdateShiftAsync(Guid id, ShiftRequest request, CancellationToken cancellationToken = default);
    Task<ShiftDto> SetShiftActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<CurrentShiftDto> GetCurrentShiftAsync(
        Guid plantId,
        DateTimeOffset? atUtc,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CalendarDto>> ListCalendarsAsync(Guid plantId, CancellationToken cancellationToken = default);
    Task<CalendarDto> CreateCalendarAsync(CalendarRequest request, CancellationToken cancellationToken = default);

    Task<CalendarDto> UpdateCalendarAsync(
        Guid id,
        CalendarRequest request,
        CancellationToken cancellationToken = default);

    Task<CalendarDto> AddCalendarExceptionAsync(
        Guid calendarId,
        CalendarExceptionDto exception,
        CancellationToken cancellationToken = default);

    Task<CalendarDto> RemoveCalendarExceptionAsync(
        Guid calendarId,
        DateOnly date,
        CancellationToken cancellationToken = default);
}

/// <summary>Pure resolution logic, separated for unit testing.</summary>
public static class ConfigurationResolution
{
    /// <summary>
    /// Picks the most specific parameter for a scope chain ordered from most specific to Global.
    /// </summary>
    public static ConfigurationParameter? PickMostSpecific(
        IEnumerable<ConfigurationParameter> candidates,
        IReadOnlyList<(ConfigurationScope Scope, Guid? Id)> chain)
    {
        var list = candidates.ToList();
        foreach (var (scope, id) in chain)
        {
            var match = list.FirstOrDefault(configurationParameter => configurationParameter.Scope == scope
                && configurationParameter.ScopeId == id);
            if (match is not null)
            {
                return match;
            }
        }
        return null;
    }
}

internal sealed class ConfigurationService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IClock clock) : IConfigurationService
{
    // ---- parameters --------------------------------------------------------------------------

    public async Task<PagedResult<ParameterDto>> ListParametersAsync(
        ConfigurationScope? scope,
        Guid? scopeId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, cancellationToken);
        var configurationParameterQuery = dbContext.ConfigurationParameters.AsNoTracking();
        if (scope is { } configurationScope)
        {
            configurationParameterQuery = configurationParameterQuery.Where(
                configurationParameter => configurationParameter.Scope == configurationScope);
        }
        if (scopeId is { } id)
        {
            configurationParameterQuery = configurationParameterQuery.Where(
                configurationParameter => configurationParameter.ScopeId == id);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            configurationParameterQuery = configurationParameterQuery.Where(configurationParameter => EF.Functions.Like(
                configurationParameter.Key.ToUpper(),
                pattern,
                "\\"));
        }
        return await configurationParameterQuery
            .OrderBy(configurationParameter => configurationParameter.Key)
            .ThenBy(configurationParameter => configurationParameter.Scope)
            .Select(configurationParameter => new ParameterDto(
                configurationParameter.Id,
                configurationParameter.Key,
                configurationParameter.Scope,
                configurationParameter.ScopeId,
                configurationParameter.DataType,
                configurationParameter.Value,
                configurationParameter.Description,
                configurationParameter.Version))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<ParameterDto> CreateParameterAsync(
        ParameterRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var configurationParameter = new ConfigurationParameter(
            request.Key,
            request.Scope,
            request.ScopeId,
            request.DataType,
            request.Value,
            request.Description);
        if (request.ScopeId is { } sessionId && !await ScopeExistsAsync(request.Scope, sessionId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.ScopeId), $"No {request.Scope} with that id exists.");
        }
        if (await dbContext.ConfigurationParameters.AnyAsync(
            existingConfigurationParameter => existingConfigurationParameter.Key == configurationParameter.Key
                && existingConfigurationParameter.Scope == configurationParameter.Scope
                && existingConfigurationParameter.ScopeId == configurationParameter.ScopeId,
            cancellationToken))
        {
            throw new ConflictException(
                $"Parameter '{configurationParameter.Key}' is already defined for this {configurationParameter.Scope} scope.");
        }
        // A key has one data type everywhere, so overrides cannot change its meaning.
        var existingType = await dbContext.ConfigurationParameters
            .Where(existingConfigurationParameter => existingConfigurationParameter.Key == configurationParameter.Key)
            .Select(existingConfigurationParameter => (ParameterDataType?)existingConfigurationParameter.DataType)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingType is { } parameterDataType && parameterDataType != configurationParameter.DataType)
        {
            throw new ConflictException(
                $"Parameter '{configurationParameter.Key}' is already defined as {parameterDataType}.");
        }
        dbContext.ConfigurationParameters.Add(configurationParameter);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(configurationParameter);
    }

    public async Task<ParameterDto> UpdateParameterAsync(
        Guid id,
        ParameterRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var configurationParameter = await dbContext.ConfigurationParameters.FirstOrDefaultAsync(
            existingConfigurationParameter => existingConfigurationParameter.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Parameter", id);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(configurationParameter, version);
        }
        configurationParameter.Update(request.Value, request.Description);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(configurationParameter);
    }

    public async Task DeleteParameterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var configurationParameter = await dbContext.ConfigurationParameters.FirstOrDefaultAsync(
            existingConfigurationParameter => existingConfigurationParameter.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Parameter", id);
        dbContext.ConfigurationParameters.Remove(configurationParameter);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResolvedParameter?> ResolveAsync(
        string key,
        ConfigurationScope scope,
        Guid? scopeId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, cancellationToken);
        var normalized = ConfigurationParameter.NormalizeKey(key);
        var chain = await BuildScopeChainAsync(scope, scopeId, cancellationToken);
        var candidates = await dbContext.ConfigurationParameters
            .AsNoTracking()
            .Where(configurationParameter => configurationParameter.Key == normalized)
            .ToListAsync(cancellationToken);
        var match = ConfigurationResolution.PickMostSpecific(candidates, chain);
        return match is null
            ? null
            : new ResolvedParameter(match.Key, match.Value, match.DataType, match.Scope, match.ScopeId);
    }

    /// <summary>Builds [(scope,id) most specific ... Global] by walking up the organization hierarchy.</summary>
    private async Task<List<(ConfigurationScope, Guid?)>> BuildScopeChainAsync(
        ConfigurationScope scope,
        Guid? scopeId,
        CancellationToken cancellationToken)
    {
        var chain = new List<(ConfigurationScope, Guid?)>();
        Guid? machine = null, workCenter = null, line = null, factory = null, plant = null;
        switch (scope)
        {
            case ConfigurationScope.Machine: machine = scopeId;
            break;
            case ConfigurationScope.WorkCenter: workCenter = scopeId;
            break;
            case ConfigurationScope.ProductionLine: line = scopeId;
            break;
            case ConfigurationScope.Factory: factory = scopeId;
            break;
            case ConfigurationScope.Plant: plant = scopeId;
            break;
        }
        if (machine is { } machineId)
        {
            chain.Add((ConfigurationScope.Machine, machineId));
            workCenter = await dbContext.Machines
                .AsNoTracking()
                .Where(existingMachine => existingMachine.Id == machineId)
                .Select(existingMachine => (Guid?)existingMachine.WorkCenterId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Machine", machineId);
        }
        if (workCenter is { } workCenterId)
        {
            chain.Add((ConfigurationScope.WorkCenter, workCenterId));
            line = await dbContext.WorkCenters
                .AsNoTracking()
                .Where(existingWorkCenter => existingWorkCenter.Id == workCenterId)
                .Select(existingWorkCenter => (Guid?)existingWorkCenter.ProductionLineId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Work center", workCenterId);
        }
        if (line is { } lineId)
        {
            chain.Add((ConfigurationScope.ProductionLine, lineId));
            var area = await dbContext.ProductionLines
                .AsNoTracking()
                .Where(productionLine => productionLine.Id == lineId)
                .Select(productionLine => (Guid?)productionLine.ProductionAreaId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Production line", lineId);
            factory = await dbContext.ProductionAreas
                .AsNoTracking()
                .Where(productionArea => productionArea.Id == area)
                .Select(productionArea => (Guid?)productionArea.FactoryId)
                .FirstOrDefaultAsync(cancellationToken);
        }
        if (factory is { } factoryId)
        {
            chain.Add((ConfigurationScope.Factory, factoryId));
            plant = await dbContext.Factories
                .AsNoTracking()
                .Where(existingFactory => existingFactory.Id == factoryId)
                .Select(existingFactory => (Guid?)existingFactory.PlantId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Factory", factoryId);
        }
        if (plant is { } plantId)
        {
            chain.Add((ConfigurationScope.Plant, plantId));
        }
        chain.Add((ConfigurationScope.Global, null));
        return chain;
    }

    private Task<bool> ScopeExistsAsync(ConfigurationScope scope, Guid id, CancellationToken cancellationToken)
    {
        return scope switch
        {
            ConfigurationScope.Plant => dbContext.Plants.AnyAsync(plant => plant.Id == id, cancellationToken),
            ConfigurationScope.Factory => dbContext.Factories.AnyAsync(factory => factory.Id == id, cancellationToken),
            ConfigurationScope.ProductionLine => dbContext.ProductionLines.AnyAsync(
                productionLine => productionLine.Id == id,
                cancellationToken),
            ConfigurationScope.WorkCenter => dbContext.WorkCenters.AnyAsync(
                workCenter => workCenter.Id == id,
                cancellationToken),
            ConfigurationScope.Machine => dbContext.Machines.AnyAsync(machine => machine.Id == id, cancellationToken),
            _ => Task.FromResult(false),
        };
    }

    private static ParameterDto Map(ConfigurationParameter configurationParameter)
    {
        return new(
            configurationParameter.Id,
            configurationParameter.Key,
            configurationParameter.Scope,
            configurationParameter.ScopeId,
            configurationParameter.DataType,
            configurationParameter.Value,
            configurationParameter.Description,
            configurationParameter.Version);
    }

    // ---- shifts ------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ShiftDto>> ListShiftsAsync(
        Guid plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, cancellationToken);
        var shifts = await dbContext.Shifts
            .AsNoTracking()
            .Where(shiftDefinition => shiftDefinition.PlantId == plantId)
            .OrderBy(shiftDefinition => shiftDefinition.StartTime)
            .ToListAsync(cancellationToken);
        return shifts.Select(Map).ToList();
    }

    public async Task<ShiftDto> CreateShiftAsync(ShiftRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        if (!await dbContext.Plants.AnyAsync(plant => plant.Id == request.PlantId, cancellationToken))
        {
            throw new NotFoundException("Plant", request.PlantId);
        }
        var shift = new ShiftDefinition(
            request.PlantId,
            request.Code,
            request.Name,
            request.StartTime,
            request.EndTime,
            request.BreakMinutes,
            request.WorkDays);
        if (await dbContext.Shifts.AnyAsync(
            shiftDefinition => shiftDefinition.PlantId == request.PlantId && shiftDefinition.Code == shift.Code,
            cancellationToken))
        {
            throw new ConflictException($"Shift {shift.Code} already exists in this plant.");
        }
        await EnsureNoOverlapAsync(shift, cancellationToken);
        dbContext.Shifts.Add(shift);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(shift);
    }

    public async Task<ShiftDto> UpdateShiftAsync(
        Guid id,
        ShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var shift = await dbContext.Shifts.FirstOrDefaultAsync(
            shiftDefinition => shiftDefinition.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Shift", id);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(shift, version);
        }
        shift.Update(request.Name, request.StartTime, request.EndTime, request.BreakMinutes, request.WorkDays);
        if (shift.IsActive)
        {
            await EnsureNoOverlapAsync(shift, cancellationToken);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(shift);
    }

    public async Task<ShiftDto> SetShiftActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var shift = await dbContext.Shifts.FirstOrDefaultAsync(
            shiftDefinition => shiftDefinition.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Shift", id);
        if (active)
        {
            await EnsureNoOverlapAsync(shift, cancellationToken);
            shift.Activate();
        }
        else
        {
            shift.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(shift);
    }

    /// <summary>Two active shifts of the same plant may not cover the same minute on the same day.</summary>
    private async Task EnsureNoOverlapAsync(ShiftDefinition shift, CancellationToken cancellationToken)
    {
        var others = await dbContext.Shifts
            .AsNoTracking()
            .Where(shiftDefinition => shiftDefinition.PlantId == shift.PlantId
                && shiftDefinition.Id != shift.Id
                && shiftDefinition.IsActive)
            .ToListAsync(cancellationToken);
        var clash = others.FirstOrDefault(shiftDefinition => ShiftOverlap.Overlaps(shift, shiftDefinition));
        if (clash is not null)
        {
            throw new ConflictException($"Shift {shift.Code} overlaps shift {clash.Code}.");
        }
    }

    public async Task<CurrentShiftDto> GetCurrentShiftAsync(
        Guid plantId,
        DateTimeOffset? atUtc,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, cancellationToken);
        var plant = await dbContext.Plants
            .AsNoTracking()
            .FirstOrDefaultAsync(existingPlant => existingPlant.Id == plantId, cancellationToken)
            ?? throw new NotFoundException("Plant", plantId);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(plant.TimeZoneId);
        var local = TimeZoneInfo.ConvertTime(atUtc ?? clock.UtcNow, timeZone).DateTime;
        var shifts = await dbContext.Shifts
            .AsNoTracking()
            .Where(shiftDefinition => shiftDefinition.PlantId == plantId && shiftDefinition.IsActive)
            .ToListAsync(cancellationToken);
        var calendar = await dbContext.Calendars
            .AsNoTracking()
            .Include(productionCalendar => productionCalendar.Exceptions)
            .Where(productionCalendar => productionCalendar.PlantId == plantId)
            .OrderBy(productionCalendar => productionCalendar.Code)
            .FirstOrDefaultAsync(cancellationToken);

        foreach (var shift in shifts)
        {
            var date = shift.GetOccurrenceDate(local);
            if (date is null)
            {
                continue;
            }
            var worked = calendar?.IsWorked(shift, date.Value) ?? shift.RunsOn(date.Value.DayOfWeek);
            if (worked)
            {
                return new CurrentShiftDto(plantId, plant.TimeZoneId, local, Map(shift), date, null);
            }
            var reason = calendar?.Exceptions.FirstOrDefault(
                calendarException => calendarException.Date == date)?.Type.ToString()
                ?? "Non-working day";
            return new CurrentShiftDto(plantId, plant.TimeZoneId, local, null, date, reason);
        }
        return new CurrentShiftDto(
            plantId,
            plant.TimeZoneId,
            local,
            null,
            null,
            shifts.Count == 0 ? "No shifts defined" : "Between shifts");
    }

    private static ShiftDto Map(ShiftDefinition shiftDefinition)
    {
        return new(
            shiftDefinition.Id,
            shiftDefinition.PlantId,
            shiftDefinition.Code,
            shiftDefinition.Name,
            shiftDefinition.StartTime,
            shiftDefinition.EndTime,
            shiftDefinition.BreakMinutes,
            shiftDefinition.WorkDays,
            shiftDefinition.IsActive,
            Math.Round(shiftDefinition.NetWorkingTime.TotalHours, 2),
            shiftDefinition.Version);
    }

    // ---- calendars ---------------------------------------------------------------------------

    public async Task<IReadOnlyList<CalendarDto>> ListCalendarsAsync(
        Guid plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Read, cancellationToken);
        var list = await dbContext.Calendars
            .AsNoTracking()
            .Include(productionCalendar => productionCalendar.Exceptions)
            .Where(productionCalendar => productionCalendar.PlantId == plantId)
            .OrderBy(productionCalendar => productionCalendar.Code)
            .ToListAsync(cancellationToken);
        return list.Select(Map).ToList();
    }

    public async Task<CalendarDto> CreateCalendarAsync(
        CalendarRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        if (!await dbContext.Plants.AnyAsync(plant => plant.Id == request.PlantId, cancellationToken))
        {
            throw new NotFoundException("Plant", request.PlantId);
        }
        var calendar = new ProductionCalendar(request.PlantId, request.Code, request.Name, request.Description);
        if (await dbContext.Calendars.AnyAsync(
            productionCalendar => productionCalendar.PlantId == request.PlantId
                && productionCalendar.Code == calendar.Code,
            cancellationToken))
        {
            throw new ConflictException($"Calendar {calendar.Code} already exists in this plant.");
        }
        dbContext.Calendars.Add(calendar);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(calendar);
    }

    public async Task<CalendarDto> UpdateCalendarAsync(
        Guid id,
        CalendarRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var calendar = await LoadCalendarAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            dbContext.ExpectVersion(calendar, version);
        }
        calendar.Update(request.Name, request.Description);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(calendar);
    }

    public async Task<CalendarDto> AddCalendarExceptionAsync(
        Guid calendarId,
        CalendarExceptionDto exception,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var calendar = await LoadCalendarAsync(calendarId, cancellationToken);
        calendar.AddException(exception.Date, exception.Type, exception.Reason);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(calendar);
    }

    public async Task<CalendarDto> RemoveCalendarExceptionAsync(
        Guid calendarId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Configuration.Manage, cancellationToken);
        var calendar = await LoadCalendarAsync(calendarId, cancellationToken);
        calendar.RemoveException(date);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(calendar);
    }

    private async Task<ProductionCalendar> LoadCalendarAsync(Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.Calendars
            .Include(productionCalendar => productionCalendar.Exceptions)
            .FirstOrDefaultAsync(productionCalendar => productionCalendar.Id == id, cancellationToken)
            ?? throw new NotFoundException("Calendar", id);
    }

    private static CalendarDto Map(ProductionCalendar productionCalendar)
    {
        return new(
            productionCalendar.Id,
            productionCalendar.PlantId,
            productionCalendar.Code,
            productionCalendar.Name,
            productionCalendar.Description,
            productionCalendar.Exceptions
                .OrderBy(calendarException => calendarException.Date)
                .Select(calendarException => new CalendarExceptionDto(
                    calendarException.Date,
                    calendarException.Type,
                    calendarException.Reason))
                .ToList(),
            productionCalendar.Version);
    }
}

/// <summary>Overlap check between weekly shift patterns, done minute-by-minute over one week.</summary>
public static class ShiftOverlap
{
    public static bool Overlaps(ShiftDefinition shiftDefinition, ShiftDefinition otherShiftDefinition)
    {
        var minutesFirst = WeekMinutes(shiftDefinition);
        return WeekMinutes(otherShiftDefinition).Any(minutesFirst.Contains);
    }

    private static HashSet<int> WeekMinutes(ShiftDefinition shiftDefinition)
    {
        const int week = 7 * 24 * 60;
        var set = new HashSet<int>();
        var duration = (int)shiftDefinition.Duration.TotalMinutes;
        var start = shiftDefinition.StartTime.Hour * 60 + shiftDefinition.StartTime.Minute;
        for (var day = 0; day < 7; day++)
        {
            // day 0 = Monday
            var dayOfWeek = (DayOfWeek)((day + 1) % 7);
            if (!shiftDefinition.RunsOn(dayOfWeek))
            {
                continue;
            }
            for (var minuteOffset = 0; minuteOffset < duration; minuteOffset++)
            {
                set.Add((day * 1440 + start + minuteOffset) % week);
            }
        }
        return set;
    }
}
