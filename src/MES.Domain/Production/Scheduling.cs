using MES.Domain.Common;

namespace MES.Domain.Production;

public enum SchedulingMode
{
    /// <summary>Every work center has unlimited capacity: operations only wait for predecessors and working time.</summary>
    Infinite = 1,
    /// <summary>Each work center runs at most as many operations at once as it has capacity units.</summary>
    Finite = 2,
}

/// <summary>The order in which jobs are loaded onto the work centers (finite scheduling).</summary>
public enum SequencingRule
{
    /// <summary>Priority 1 first, then earliest due date.</summary>
    Priority = 1,
    /// <summary>Earliest due date first (orders without a due date last).</summary>
    EarliestDueDate = 2,
    /// <summary>Shortest remaining work first.</summary>
    ShortestProcessingTime = 3,
    /// <summary>Oldest order first.</summary>
    FirstInFirstOut = 4,
}

/// <summary>
/// Working time of a work center as a sorted list of non-overlapping windows. An empty calendar means the work
/// center works around the clock.
/// </summary>
public sealed class WorkingCalendar
{
    private readonly List<(DateTimeOffset Start, DateTimeOffset End)> _windows;

    public WorkingCalendar(IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> windows)
    {
        var sorted = windows.Where(window => window.End > window.Start).OrderBy(window => window.Start).ToList();
        _windows = [];
        foreach (var window in sorted)
        {
            if (_windows.Count > 0 && window.Start <= _windows[^1].End)
            {
                var last = _windows[^1];
                _windows[^1] = (last.Start, window.End > last.End ? window.End : last.End);
            }
            else
            {
                _windows.Add(window);
            }
        }
    }

    public static WorkingCalendar AroundTheClock { get; } = new([]);

    public bool IsAroundTheClock => _windows.Count == 0;
    public IReadOnlyList<(DateTimeOffset Start, DateTimeOffset End)> Windows => _windows;
    public DateTimeOffset? HorizonEnd => _windows.Count == 0 ? null : _windows[^1].End;

    /// <summary>The first working instant at or after <paramref name="from"/>.</summary>
    public DateTimeOffset NextWorking(DateTimeOffset from)
    {
        if (IsAroundTheClock)
        {
            return from;
        }
        foreach (var window in _windows)
        {
            if (from < window.Start)
            {
                return window.Start;
            }
            if (from < window.End)
            {
                return from;
            }
        }
        return from; // beyond the horizon: continuous
    }

    /// <summary>Adds working time. Past the last window the calendar is treated as continuous; <paramref name="beyondHorizon"/> says so.</summary>
    public DateTimeOffset Advance(DateTimeOffset from, decimal seconds, out bool beyondHorizon)
    {
        beyondHorizon = false;
        if (seconds <= 0)
        {
            return from;
        }
        var remaining = TimeSpan.FromSeconds((double)seconds);
        if (IsAroundTheClock)
        {
            return from + remaining;
        }
        var cursor = from;
        foreach (var window in _windows)
        {
            if (cursor >= window.End)
            {
                continue;
            }
            if (cursor < window.Start)
            {
                cursor = window.Start;
            }
            var available = window.End - cursor;
            if (available >= remaining)
            {
                return cursor + remaining;
            }
            remaining -= available;
            cursor = window.End;
        }
        beyondHorizon = true;
        return cursor + remaining;
    }
}

public sealed record ScheduleTask(
    Guid OperationId,
    int OperationNumber,
    IReadOnlyList<int> Predecessors,
    Guid? WorkCenterId,
    decimal SetupSeconds,
    decimal RunSeconds,
    bool IsDone,
    bool IsRunning);

public sealed record ScheduleJob(
    Guid OrderId,
    string OrderNumber,
    Guid ProductId,
    int Priority,
    DateTimeOffset? EarliestStart,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ScheduleTask> Tasks)
{
    public decimal RemainingSeconds => Tasks
        .Where(scheduleTask => !scheduleTask.IsDone)
        .Sum(scheduleTask => scheduleTask.SetupSeconds + scheduleTask.RunSeconds);
}

/// <summary>Capacity of a work center: parallel units (machines or crews) and working time.</summary>
public sealed record WorkCenterCapacity(Guid WorkCenterId, int Units, WorkingCalendar Calendar);

public sealed record ScheduleOptions(
    SchedulingMode Mode,
    SequencingRule Rule,
    DateTimeOffset Now,
    bool OptimizeChangeovers = true);

public sealed record ScheduledTask(
    Guid OrderId,
    Guid OperationId,
    int OperationNumber,
    Guid? WorkCenterId,
    int Lane,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal WorkSeconds,
    bool SetupSaved);

public sealed record ScheduledJob(
    Guid OrderId,
    string OrderNumber,
    int Sequence,
    DateTimeOffset Start,
    DateTimeOffset End,
    DateTimeOffset? DueDate)
{
    public TimeSpan Lateness => DueDate is { } dueDateValue && End > dueDateValue ? End - dueDateValue : TimeSpan.Zero;
    public bool IsLate => Lateness > TimeSpan.Zero;
}

public sealed record WorkCenterLoad(
    Guid WorkCenterId,
    int Units,
    int Operations,
    decimal WorkHours,
    DateTimeOffset? FirstStart,
    DateTimeOffset? LastEnd,
    decimal UtilizationPercent);

public sealed record ScheduleResult(
    SchedulingMode Mode,
    SequencingRule Rule,
    IReadOnlyList<ScheduledJob> Jobs,
    IReadOnlyList<ScheduledTask> Tasks,
    IReadOnlyList<WorkCenterLoad> Loads,
    IReadOnlyList<string> Warnings,
    int SetupsSaved);

/// <summary>
/// Forward scheduler for production orders. Jobs are taken in the order of the sequencing rule; each job's
/// operations are placed in precedence order, as early as their predecessors, the job's earliest start, the work
/// center's working time and (finite mode) a free capacity unit allow. With changeover optimisation a unit whose
/// last job was the same product is preferred and the setup time is saved. It is a constructive heuristic, not an
/// optimiser: it does not move jobs that are already placed.
/// </summary>
public static class ProductionScheduler
{
    /// <summary>
    /// Builds working windows from shift definitions for <paramref name="days"/> production days starting at
    /// <paramref name="from"/>'s date in the plant time zone. Each shift contributes one window from its start for
    /// its net working time (breaks are taken off the end of the shift, because break times are not modelled).
    /// The production calendar decides holidays, shutdowns and extra working days. No shifts = around the clock.
    /// </summary>
    public static WorkingCalendar CalendarFromShifts(
        IEnumerable<Configuration.ShiftDefinition> shifts,
        Configuration.ProductionCalendar? calendar,
        TimeZoneInfo timeZone,
        DateTimeOffset from,
        int days)
    {
        var active = shifts.Where(shiftDefinition => shiftDefinition.IsActive).ToList();
        if (active.Count == 0)
        {
            return WorkingCalendar.AroundTheClock;
        }
        var windows = new List<(DateTimeOffset, DateTimeOffset)>();
        var firstDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(from, timeZone).DateTime).AddDays(-1);
        for (var dayOffset = 0; dayOffset <= days + 1; dayOffset++)
        {
            var date = firstDay.AddDays(dayOffset);
            foreach (var shift in active)
            {
                var worked = calendar?.IsWorked(shift, date) ?? shift.RunsOn(date.DayOfWeek);
                if (!worked)
                {
                    continue;
                }
                var localStart = date.ToDateTime(shift.StartTime);
                // Windows are kept in UTC: the database stores only UTC times (PostgreSQL rejects other offsets).
                var start = new DateTimeOffset(localStart, timeZone.GetUtcOffset(localStart)).ToUniversalTime();
                var end = start + shift.NetWorkingTime;
                if (end > from)
                {
                    windows.Add((start < from ? from : start, end));
                }
            }
        }
        return new WorkingCalendar(windows);
    }

    public static ScheduleResult Schedule(
        IEnumerable<ScheduleJob> jobs,
        IReadOnlyDictionary<Guid, WorkCenterCapacity> capacities,
        ScheduleOptions options)
    {
        var ordered = Sequence(jobs, options.Rule).ToList();
        var warnings = new List<string>();
        var tasks = new List<ScheduledTask>();
        var scheduledJobs = new List<ScheduledJob>();
        // Per work center: next free time and last product of each unit.
        var lanes = new Dictionary<Guid, (DateTimeOffset Free, Guid? Product)[]>();
        var setupsSaved = 0;
        var beyondWarned = new HashSet<Guid>();

        var sequence = 0;
        foreach (var job in ordered)
        {
            var order = TopologicalOrder(job.Tasks)
                ?? throw new DomainException($"Order {job.OrderNumber} has a loop in its operation sequence.");
            var finish = new Dictionary<int, DateTimeOffset>();
            var jobStart = job.EarliestStart is { } earliestStart && earliestStart > options.Now
                ? earliestStart
                : options.Now;
            DateTimeOffset? first = null;
            DateTimeOffset last = jobStart;
            foreach (var task in order)
            {
                var ready = task.Predecessors
                    .Where(finish.ContainsKey)
                    .Select(predecessor => finish[predecessor])
                    .DefaultIfEmpty(jobStart)
                    .Max();
                if (ready < jobStart)
                {
                    ready = jobStart;
                }
                if (task.IsDone)
                {
                    finish[task.OperationNumber] = ready;
                    continue;
                }

                var calendar = task.WorkCenterId is { } workCenterId
                    && capacities.TryGetValue(workCenterId, out var capacity)
                    ? capacity.Calendar
                    : WorkingCalendar.AroundTheClock;
                var lane = -1;
                var setupSaved = false;
                var start = calendar.NextWorking(ready);
                if (task.IsRunning)
                {
                    start = options.Now;
                } // already on the machine: continue now

                if (options.Mode == SchedulingMode.Finite && task.WorkCenterId is { } workCenterIdValue)
                {
                    var units = capacities.TryGetValue(workCenterIdValue, out var workCenterCapacity)
                        ? Math.Max(1, workCenterCapacity.Units)
                        : 1;
                    if (!lanes.TryGetValue(workCenterIdValue, out var laneState))
                    {
                        lanes[workCenterIdValue] = laneState = Enumerable
                            .Repeat<(DateTimeOffset, Guid?)>((options.Now, null), units)
                            .ToArray();
                    }
                    (lane, start, setupSaved) = PickLane(
                        laneState,
                        ready,
                        calendar,
                        job.ProductId,
                        task,
                        options,
                        start);
                }
                var work = task.RunSeconds + (setupSaved || task.IsRunning ? 0 : task.SetupSeconds);
                var end = calendar.Advance(start, work, out var beyond);
                if (beyond && beyondWarned.Add(Guid.Empty))
                {
                    warnings.Add(
                        "Work beyond the end of the defined shift calendar was scheduled around the clock. Extend the shifts or the horizon.");
                }
                if (setupSaved)
                {
                    setupsSaved++;
                }

                if (lane >= 0 && task.WorkCenterId is { } workCenterBookings)
                {
                    lanes[workCenterBookings][lane] = (end, job.ProductId);
                }
                tasks.Add(new ScheduledTask(
                    job.OrderId,
                    task.OperationId,
                    task.OperationNumber,
                    task.WorkCenterId,
                    Math.Max(lane, 0),
                    start,
                    end,
                    work,
                    setupSaved));
                finish[task.OperationNumber] = end;
                first = first is null || start < first ? start : first;
                if (end > last)
                {
                    last = end;
                }
            }
            scheduledJobs.Add(new ScheduledJob(
                job.OrderId,
                job.OrderNumber,
                ++sequence,
                first ?? jobStart,
                last,
                job.DueDate));
        }

        foreach (var late in scheduledJobs.Where(scheduledJob => scheduledJob.IsLate))
        {
            warnings.Add($"Order {late.OrderNumber} finishes {FormatSpan(late.Lateness)} after its due date.");
        }
        var loads = tasks
            .Where(scheduledTask => scheduledTask.WorkCenterId is not null)
            .GroupBy(scheduledTask => scheduledTask.WorkCenterId!.Value)
            .Select(scheduledTaskGroup =>
        {
            var units = capacities.TryGetValue(scheduledTaskGroup.Key, out var workCenterCapacity)
                ? Math.Max(1, workCenterCapacity.Units)
                : 1;
            var firstStart = scheduledTaskGroup.Min(scheduledTask => scheduledTask.Start);
            var lastEnd = scheduledTaskGroup.Max(scheduledTask => scheduledTask.End);
            var hours = scheduledTaskGroup.Sum(scheduledTask => scheduledTask.WorkSeconds) / 3600m;
            var calendar = capacities.TryGetValue(scheduledTaskGroup.Key, out var foundCapacity)
                ? foundCapacity.Calendar
                : WorkingCalendar.AroundTheClock;
            var available = AvailableHours(calendar, firstStart, lastEnd) * units;
            return new WorkCenterLoad(
                scheduledTaskGroup.Key,
                units,
                scheduledTaskGroup.Count(),
                Math.Round(hours, 2),
                firstStart,
                lastEnd,
                available <= 0 ? 0 : Math.Round(Math.Min(999, hours / available * 100), 1));
        })
            .ToList();
        return new ScheduleResult(options.Mode, options.Rule, scheduledJobs, tasks, loads, warnings, setupsSaved);
    }

    private static (int Lane, DateTimeOffset Start, bool SetupSaved) PickLane(
        (DateTimeOffset Free, Guid? Product)[] lanes,
        DateTimeOffset ready,
        WorkingCalendar calendar,
        Guid productId,
        ScheduleTask task,
        ScheduleOptions options,
        DateTimeOffset runningStart)
    {
        var best = (Lane: -1, Start: DateTimeOffset.MaxValue, Finish: decimal.MaxValue, Saved: false);
        for (var index = 0; index < lanes.Length; index++)
        {
            var start = task.IsRunning
                ? runningStart
                : calendar.NextWorking(lanes[index].Free > ready ? lanes[index].Free : ready);
            var saved = options.OptimizeChangeovers
                && task.SetupSeconds > 0
                && !task.IsRunning
                && lanes[index].Product == productId;
            // Compare by finish (start + work) so a unit that saves a setup can win over one that is free slightly earlier.
            var finish = (decimal)(start - options.Now).TotalSeconds + task.RunSeconds + (saved
                ? 0
                : task.SetupSeconds);
            if (finish < best.Finish)
            {
                best = (index, start, finish, saved);
            }
        }
        return (best.Lane, best.Start, best.Saved);
    }

    public static IEnumerable<ScheduleJob> Sequence(IEnumerable<ScheduleJob> jobs, SequencingRule rule)
    {
        return rule switch
        {
            SequencingRule.Priority => jobs
                .OrderBy(scheduleJob => scheduleJob.Priority)
                .ThenBy(scheduleJob => scheduleJob.DueDate ?? DateTimeOffset.MaxValue)
                .ThenBy(scheduleJob => scheduleJob.CreatedAt),
            SequencingRule.EarliestDueDate => jobs
                .OrderBy(scheduleJob => scheduleJob.DueDate ?? DateTimeOffset.MaxValue)
                .ThenBy(scheduleJob => scheduleJob.Priority)
                .ThenBy(scheduleJob => scheduleJob.CreatedAt),
            SequencingRule.ShortestProcessingTime => jobs
                .OrderBy(scheduleJob => scheduleJob.RemainingSeconds)
                .ThenBy(scheduleJob => scheduleJob.Priority)
                .ThenBy(scheduleJob => scheduleJob.CreatedAt),
            _ => jobs
                .OrderBy(scheduleJob => scheduleJob.CreatedAt)
                .ThenBy(scheduleJob => scheduleJob.OrderNumber, StringComparer.Ordinal),
        };
    }

    private static List<ScheduleTask>? TopologicalOrder(IReadOnlyList<ScheduleTask> tasks)
    {
        var byNumber = tasks.ToDictionary(scheduleTask => scheduleTask.OperationNumber);
        var result = new List<ScheduleTask>();
        var state = new Dictionary<int, int>();
        bool Visit(ScheduleTask scheduleTask)
        {
            if (state.TryGetValue(scheduleTask.OperationNumber, out var visitState))
            {
                return visitState == 2;
            }
            state[scheduleTask.OperationNumber] = 1;
            foreach (var predecessor in scheduleTask.Predecessors
                .Where(byNumber.ContainsKey)
                .OrderBy(predecessor => predecessor))
            {
                if (!Visit(byNumber[predecessor]))
                {
                    return false;
                }
            }
            state[scheduleTask.OperationNumber] = 2;
            result.Add(scheduleTask);
            return true;
        }
        foreach (var scheduleTask in tasks.OrderBy(scheduleTask => scheduleTask.OperationNumber))
        {
            if (!Visit(scheduleTask))
            {
                return null;
            }
        }
        return result;
    }

    private static decimal AvailableHours(WorkingCalendar calendar, DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from)
        {
            return 0;
        }
        if (calendar.IsAroundTheClock)
        {
            return (decimal)(to - from).TotalHours;
        }
        decimal hours = 0;
        foreach (var window in calendar.Windows)
        {
            var overlapStart = window.Start > from ? window.Start : from;
            var overlapEnd = window.End < to ? window.End : to;
            if (overlapEnd > overlapStart)
            {
                hours += (decimal)(overlapEnd - overlapStart).TotalHours;
            }
        }
        if (calendar.HorizonEnd is { } horizonEnd && to > horizonEnd)
        {
            hours += (decimal)(to - (horizonEnd > from ? horizonEnd : from)).TotalHours;
        }
        return hours;
    }

    private static string FormatSpan(TimeSpan span)
    {
        return span.TotalDays >= 1 ? $"{span.TotalDays:0.#} days"
            : span.TotalHours >= 1 ? $"{span.TotalHours:0.#} hours"
            : $"{Math.Ceiling(span.TotalMinutes)} minutes";
    }
}
