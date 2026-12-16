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
        var sorted = windows.Where(w => w.End > w.Start).OrderBy(w => w.Start).ToList();
        _windows = [];
        foreach (var w in sorted)
        {
            if (_windows.Count > 0 && w.Start <= _windows[^1].End)
            {
                var last = _windows[^1];
                _windows[^1] = (last.Start, w.End > last.End ? w.End : last.End);
            }
            else _windows.Add(w);
        }
    }

    public static WorkingCalendar AroundTheClock { get; } = new([]);

    public bool IsAroundTheClock => _windows.Count == 0;
    public IReadOnlyList<(DateTimeOffset Start, DateTimeOffset End)> Windows => _windows;
    public DateTimeOffset? HorizonEnd => _windows.Count == 0 ? null : _windows[^1].End;

    /// <summary>The first working instant at or after <paramref name="from"/>.</summary>
    public DateTimeOffset NextWorking(DateTimeOffset from)
    {
        if (IsAroundTheClock) return from;
        foreach (var w in _windows)
        {
            if (from < w.Start) return w.Start;
            if (from < w.End) return from;
        }
        return from; // beyond the horizon: continuous
    }

    /// <summary>Adds working time. Past the last window the calendar is treated as continuous; <paramref name="beyondHorizon"/> says so.</summary>
    public DateTimeOffset Advance(DateTimeOffset from, decimal seconds, out bool beyondHorizon)
    {
        beyondHorizon = false;
        if (seconds <= 0) return from;
        var remaining = TimeSpan.FromSeconds((double)seconds);
        if (IsAroundTheClock) return from + remaining;
        var t = from;
        foreach (var w in _windows)
        {
            if (t >= w.End) continue;
            if (t < w.Start) t = w.Start;
            var available = w.End - t;
            if (available >= remaining) return t + remaining;
            remaining -= available;
            t = w.End;
        }
        beyondHorizon = true;
        return t + remaining;
    }
}

public sealed record ScheduleTask(Guid OperationId, int OperationNumber, IReadOnlyList<int> Predecessors, Guid? WorkCenterId,
    decimal SetupSeconds, decimal RunSeconds, bool IsDone, bool IsRunning);

public sealed record ScheduleJob(Guid OrderId, string OrderNumber, Guid ProductId, int Priority, DateTimeOffset? EarliestStart, DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt, IReadOnlyList<ScheduleTask> Tasks)
{
    public decimal RemainingSeconds => Tasks.Where(t => !t.IsDone).Sum(t => t.SetupSeconds + t.RunSeconds);
}

/// <summary>Capacity of a work center: parallel units (machines or crews) and working time.</summary>
public sealed record WorkCenterCapacity(Guid WorkCenterId, int Units, WorkingCalendar Calendar);

public sealed record ScheduleOptions(SchedulingMode Mode, SequencingRule Rule, DateTimeOffset Now, bool OptimizeChangeovers = true);

public sealed record ScheduledTask(Guid OrderId, Guid OperationId, int OperationNumber, Guid? WorkCenterId, int Lane, DateTimeOffset Start, DateTimeOffset End,
    decimal WorkSeconds, bool SetupSaved);

public sealed record ScheduledJob(Guid OrderId, string OrderNumber, int Sequence, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset? DueDate)
{
    public TimeSpan Lateness => DueDate is { } d && End > d ? End - d : TimeSpan.Zero;
    public bool IsLate => Lateness > TimeSpan.Zero;
}

public sealed record WorkCenterLoad(Guid WorkCenterId, int Units, int Operations, decimal WorkHours, DateTimeOffset? FirstStart, DateTimeOffset? LastEnd, decimal UtilizationPercent);

public sealed record ScheduleResult(SchedulingMode Mode, SequencingRule Rule, IReadOnlyList<ScheduledJob> Jobs, IReadOnlyList<ScheduledTask> Tasks,
    IReadOnlyList<WorkCenterLoad> Loads, IReadOnlyList<string> Warnings, int SetupsSaved);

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
    public static WorkingCalendar CalendarFromShifts(IEnumerable<Configuration.ShiftDefinition> shifts, Configuration.ProductionCalendar? calendar,
        TimeZoneInfo timeZone, DateTimeOffset from, int days)
    {
        var active = shifts.Where(s => s.IsActive).ToList();
        if (active.Count == 0) return WorkingCalendar.AroundTheClock;
        var windows = new List<(DateTimeOffset, DateTimeOffset)>();
        var firstDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(from, timeZone).DateTime).AddDays(-1);
        for (var d = 0; d <= days + 1; d++)
        {
            var date = firstDay.AddDays(d);
            foreach (var shift in active)
            {
                var worked = calendar?.IsWorked(shift, date) ?? shift.RunsOn(date.DayOfWeek);
                if (!worked) continue;
                var localStart = date.ToDateTime(shift.StartTime);
                var start = new DateTimeOffset(localStart, timeZone.GetUtcOffset(localStart));
                var end = start + shift.NetWorkingTime;
                if (end > from) windows.Add((start < from ? from : start, end));
            }
        }
        return new WorkingCalendar(windows);
    }

    public static ScheduleResult Schedule(IEnumerable<ScheduleJob> jobs, IReadOnlyDictionary<Guid, WorkCenterCapacity> capacities, ScheduleOptions options)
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
            var order = TopologicalOrder(job.Tasks) ?? throw new DomainException($"Order {job.OrderNumber} has a loop in its operation sequence.");
            var finish = new Dictionary<int, DateTimeOffset>();
            var jobStart = job.EarliestStart is { } es && es > options.Now ? es : options.Now;
            DateTimeOffset? first = null;
            DateTimeOffset last = jobStart;
            foreach (var task in order)
            {
                var ready = task.Predecessors.Where(finish.ContainsKey).Select(p => finish[p]).DefaultIfEmpty(jobStart).Max();
                if (ready < jobStart) ready = jobStart;
                if (task.IsDone) { finish[task.OperationNumber] = ready; continue; }

                var calendar = task.WorkCenterId is { } wcId && capacities.TryGetValue(wcId, out var cap) ? cap.Calendar : WorkingCalendar.AroundTheClock;
                var lane = -1;
                var setupSaved = false;
                var start = calendar.NextWorking(ready);
                if (task.IsRunning) start = options.Now; // already on the machine: continue now

                if (options.Mode == SchedulingMode.Finite && task.WorkCenterId is { } wc)
                {
                    var units = capacities.TryGetValue(wc, out var c) ? Math.Max(1, c.Units) : 1;
                    if (!lanes.TryGetValue(wc, out var laneState))
                        lanes[wc] = laneState = Enumerable.Repeat<(DateTimeOffset, Guid?)>((options.Now, null), units).ToArray();
                    (lane, start, setupSaved) = PickLane(laneState, ready, calendar, job.ProductId, task, options, start);
                }
                var work = task.RunSeconds + (setupSaved || task.IsRunning ? 0 : task.SetupSeconds);
                var end = calendar.Advance(start, work, out var beyond);
                if (beyond && beyondWarned.Add(Guid.Empty))
                    warnings.Add("Work beyond the end of the defined shift calendar was scheduled around the clock. Extend the shifts or the horizon.");
                if (setupSaved) setupsSaved++;

                if (lane >= 0 && task.WorkCenterId is { } wcBook) lanes[wcBook][lane] = (end, job.ProductId);
                tasks.Add(new ScheduledTask(job.OrderId, task.OperationId, task.OperationNumber, task.WorkCenterId, Math.Max(lane, 0), start, end, work, setupSaved));
                finish[task.OperationNumber] = end;
                first = first is null || start < first ? start : first;
                if (end > last) last = end;
            }
            scheduledJobs.Add(new ScheduledJob(job.OrderId, job.OrderNumber, ++sequence, first ?? jobStart, last, job.DueDate));
        }

        foreach (var late in scheduledJobs.Where(j => j.IsLate))
            warnings.Add($"Order {late.OrderNumber} finishes {FormatSpan(late.Lateness)} after its due date.");
        var loads = tasks.Where(t => t.WorkCenterId is not null).GroupBy(t => t.WorkCenterId!.Value).Select(g =>
        {
            var units = capacities.TryGetValue(g.Key, out var c) ? Math.Max(1, c.Units) : 1;
            var firstStart = g.Min(t => t.Start);
            var lastEnd = g.Max(t => t.End);
            var hours = g.Sum(t => t.WorkSeconds) / 3600m;
            var calendar = capacities.TryGetValue(g.Key, out var cc) ? cc.Calendar : WorkingCalendar.AroundTheClock;
            var available = AvailableHours(calendar, firstStart, lastEnd) * units;
            return new WorkCenterLoad(g.Key, units, g.Count(), Math.Round(hours, 2), firstStart, lastEnd, available <= 0 ? 0 : Math.Round(Math.Min(999, hours / available * 100), 1));
        }).ToList();
        return new ScheduleResult(options.Mode, options.Rule, scheduledJobs, tasks, loads, warnings, setupsSaved);
    }

    private static (int Lane, DateTimeOffset Start, bool SetupSaved) PickLane((DateTimeOffset Free, Guid? Product)[] lanes, DateTimeOffset ready,
        WorkingCalendar calendar, Guid productId, ScheduleTask task, ScheduleOptions options, DateTimeOffset runningStart)
    {
        var best = (Lane: -1, Start: DateTimeOffset.MaxValue, Finish: decimal.MaxValue, Saved: false);
        for (var i = 0; i < lanes.Length; i++)
        {
            var start = task.IsRunning ? runningStart : calendar.NextWorking(lanes[i].Free > ready ? lanes[i].Free : ready);
            var saved = options.OptimizeChangeovers && task.SetupSeconds > 0 && !task.IsRunning && lanes[i].Product == productId;
            // Compare by finish (start + work) so a unit that saves a setup can win over one that is free slightly earlier.
            var finish = (decimal)(start - options.Now).TotalSeconds + task.RunSeconds + (saved ? 0 : task.SetupSeconds);
            if (finish < best.Finish) best = (i, start, finish, saved);
        }
        return (best.Lane, best.Start, best.Saved);
    }

    public static IEnumerable<ScheduleJob> Sequence(IEnumerable<ScheduleJob> jobs, SequencingRule rule) => rule switch
    {
        SequencingRule.Priority => jobs.OrderBy(j => j.Priority).ThenBy(j => j.DueDate ?? DateTimeOffset.MaxValue).ThenBy(j => j.CreatedAt),
        SequencingRule.EarliestDueDate => jobs.OrderBy(j => j.DueDate ?? DateTimeOffset.MaxValue).ThenBy(j => j.Priority).ThenBy(j => j.CreatedAt),
        SequencingRule.ShortestProcessingTime => jobs.OrderBy(j => j.RemainingSeconds).ThenBy(j => j.Priority).ThenBy(j => j.CreatedAt),
        _ => jobs.OrderBy(j => j.CreatedAt).ThenBy(j => j.OrderNumber, StringComparer.Ordinal),
    };

    private static List<ScheduleTask>? TopologicalOrder(IReadOnlyList<ScheduleTask> tasks)
    {
        var byNumber = tasks.ToDictionary(t => t.OperationNumber);
        var result = new List<ScheduleTask>();
        var state = new Dictionary<int, int>();
        bool Visit(ScheduleTask t)
        {
            if (state.TryGetValue(t.OperationNumber, out var s)) return s == 2;
            state[t.OperationNumber] = 1;
            foreach (var p in t.Predecessors.Where(byNumber.ContainsKey).OrderBy(p => p))
                if (!Visit(byNumber[p])) return false;
            state[t.OperationNumber] = 2;
            result.Add(t);
            return true;
        }
        foreach (var t in tasks.OrderBy(t => t.OperationNumber))
            if (!Visit(t)) return null;
        return result;
    }

    private static decimal AvailableHours(WorkingCalendar calendar, DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from) return 0;
        if (calendar.IsAroundTheClock) return (decimal)(to - from).TotalHours;
        decimal hours = 0;
        foreach (var w in calendar.Windows)
        {
            var s = w.Start > from ? w.Start : from;
            var e = w.End < to ? w.End : to;
            if (e > s) hours += (decimal)(e - s).TotalHours;
        }
        if (calendar.HorizonEnd is { } h && to > h) hours += (decimal)(to - (h > from ? h : from)).TotalHours;
        return hours;
    }

    private static string FormatSpan(TimeSpan t) => t.TotalDays >= 1 ? $"{t.TotalDays:0.#} days" : t.TotalHours >= 1 ? $"{t.TotalHours:0.#} hours" : $"{Math.Ceiling(t.TotalMinutes)} minutes";
}
