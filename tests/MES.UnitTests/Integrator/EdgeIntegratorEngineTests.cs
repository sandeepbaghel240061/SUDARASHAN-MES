using MES.Domain.Machines;
using MES.EdgeGateway.Integrator;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Integrator;
using Microsoft.Extensions.Logging.Abstractions;

namespace MES.UnitTests.Integrator;

/// <summary>The Machine Integrator client: local queue database and the action engine of the edge gateway.</summary>
public sealed class EdgeIntegratorEngineTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mes-integrator-tests-" + Guid.NewGuid().ToString("N"));
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
    private readonly RecordingWriteDispatcher _dispatcher = new();
    private readonly List<IDisposable> _disposables = [];

    private static readonly Guid RunTagId = Guid.NewGuid();
    private static readonly Guid SetpointTagId = Guid.NewGuid();
    private static readonly Guid ConnectionId = Guid.NewGuid();

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan span) => _now = _now.Add(span);
    }

    private sealed class RecordingWriteDispatcher : IEdgeWriteDispatcher
    {
        public List<EdgeWriteCommand> Writes { get; } = [];
        public bool ConnectionRunning { get; set; } = true;

        public bool TryQueueWrite(EdgeWriteCommand command)
        {
            if (!ConnectionRunning)
            {
                return false;
            }
            Writes.Add(command);
            return true;
        }
    }

    private (EdgeIntegratorEngine Engine, IntegratorStore Store) CreateEngine()
    {
        var store = new IntegratorStore(Path.Combine(_directory, "integrator.db"));
        _disposables.Add(store);
        var engine = new EdgeIntegratorEngine(
            store,
            _dispatcher,
            new EdgeIntegratorSettings { LogDirectory = "logs", NonPersistentExpirySeconds = 60 },
            _directory,
            _time,
            NullLogger.Instance);
        return (engine, store);
    }

    private static EdgeActionDefinition Action(
        string code,
        ActionType type,
        string parametersJson,
        int sequence = 1,
        string? queue = null,
        bool persistent = false,
        int attempts = 1)
    {
        return new EdgeActionDefinition(Guid.NewGuid(), code, sequence, type, queue, persistent, attempts, 0, parametersJson);
    }

    private static EdgeActionGroupDefinition Group(
        string code,
        IReadOnlyList<EdgeActionDefinition> actions,
        bool onStartup = false,
        bool onPointChange = false,
        string? changeCondition = null,
        int? intervalSeconds = null)
    {
        return new EdgeActionGroupDefinition(
            Guid.NewGuid(),
            code,
            onStartup,
            false,
            false,
            intervalSeconds,
            null,
            onPointChange,
            changeCondition,
            [
                new EdgeActionPoint(RunTagId, "PLC1\\Run", TagDataType.Boolean, true),
                new EdgeActionPoint(SetpointTagId, "PLC1\\Setpoint", TagDataType.Float64, false),
            ],
            actions);
    }

    private static EdgeConfigurationDocument Configuration(
        IReadOnlyList<EdgeActionGroupDefinition> groups,
        int version = 1,
        IntegratorExecutionMode mode = IntegratorExecutionMode.Edge)
    {
        var tags = new List<EdgeTagDefinition>
        {
            new(RunTagId, "Run", "A1", TagDataType.Boolean, TagAccess.Read, 1, 0, 0, false),
            new(SetpointTagId, "Setpoint", "A2", TagDataType.Float64, TagAccess.ReadWrite, 1, 0, 0, false),
        };
        var connection = new EdgeConnectionDefinition(
            ConnectionId, Guid.NewGuid(), "PLC1", "M1", MachineProtocol.Simulator, "sim", null, null, 1000, 1000, 1, 10, tags);
        return new EdgeConfigurationDocument(
            Guid.NewGuid(), "GW1", true, version, true, new EdgeTransferSettings(500, 1000, 30), [connection], mode, groups);
    }

    private EdgeSample Sample(Guid tagId, string value)
    {
        return new EdgeSample(tagId, value, TagQuality.Good, _time.GetUtcNow());
    }

    private static string LogParameters(string fileName, string format)
    {
        return ActionParameters.Serialize(new LogToFileParameters(fileName, format));
    }

    [Fact]
    public async Task A_startup_group_logs_to_a_file_in_the_local_log_folder()
    {
        var (engine, store) = CreateEngine();
        var group = Group(
            "STARTUP-LOG",
            [Action("LOG", ActionType.LogToFile, LogParameters("start.log", "gateway started"))],
            onStartup: true);

        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);

        var logLines = File.ReadAllLines(Path.Combine(_directory, "logs", "start.log"));
        logLines.ShouldBe(["gateway started"]);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(1);
    }

    [Fact]
    public async Task A_point_change_runs_only_when_the_condition_is_true_and_uses_the_values_of_the_trigger()
    {
        var (engine, _) = CreateEngine();
        var group = Group(
            "ON-RUN",
            [Action("LOG", ActionType.LogToFile, LogParameters("run.log", "run={PLC1\\Run.Value} was={PLC1\\Run.Previous}"))],
            onPointChange: true,
            changeCondition: "{PLC1\\Run} == true");
        engine.ApplyConfiguration(Configuration([group]));

        engine.OnSamples([Sample(RunTagId, "false")]);
        engine.OnSamples([Sample(RunTagId, "true")]);
        engine.OnSamples([Sample(RunTagId, "true")]);
        await engine.RunRoundAsync(CancellationToken.None);

        File.ReadAllLines(Path.Combine(_directory, "logs", "run.log")).ShouldBe(["run=true was=false"]);
    }

    [Fact]
    public async Task A_change_that_is_older_than_the_maximum_age_does_not_trigger()
    {
        var (engine, store) = CreateEngine();
        var group = Group("ON-RUN", [Action("LOG", ActionType.LogToFile, LogParameters("x.log", "x"))], onPointChange: true);
        engine.ApplyConfiguration(Configuration([group]));

        var staleSample = new EdgeSample(RunTagId, "true", TagQuality.Good, _time.GetUtcNow().AddMinutes(-10));
        engine.OnSamples([staleSample]);

        store.LoadDue(_time.GetUtcNow(), 10).Count.ShouldBe(0);
    }

    [Fact]
    public async Task An_interval_group_runs_when_the_interval_has_passed()
    {
        var (engine, store) = CreateEngine();
        var group = Group("TICK", [Action("LOG", ActionType.LogToFile, LogParameters("tick.log", "tick"))], intervalSeconds: 30);
        engine.ApplyConfiguration(Configuration([group]));

        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(0);

        _time.Advance(TimeSpan.FromSeconds(31));
        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(1);
    }

    [Fact]
    public async Task A_write_action_sends_the_value_to_the_connection_and_checks_it_first()
    {
        var (engine, store) = CreateEngine();
        var writeParameters = ActionParameters.Serialize(new WriteTagsParameters(
            [new WriteAssignment("PLC1\\Setpoint", "'42.5'")],
            "reset"));
        var group = Group("WRITE", [Action("W", ActionType.WriteTags, writeParameters)], onStartup: true);

        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);

        _dispatcher.Writes.Count.ShouldBe(1);
        _dispatcher.Writes[0].ConnectionId.ShouldBe(ConnectionId);
        _dispatcher.Writes[0].TagId.ShouldBe(SetpointTagId);
        _dispatcher.Writes[0].Value.ShouldBe("42.5");
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(1);
    }

    [Fact]
    public async Task A_write_to_a_read_only_point_fails_and_is_not_sent()
    {
        var (engine, store) = CreateEngine();
        var writeParameters = ActionParameters.Serialize(new WriteTagsParameters(
            [new WriteAssignment("PLC1\\Run", "'1'")],
            null));
        var group = Group("WRITE", [Action("W", ActionType.WriteTags, writeParameters)], onStartup: true);

        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);

        _dispatcher.Writes.ShouldBeEmpty();
        store.CountWithStatus(ActionExecutionStatus.Failed).ShouldBe(1);
        var report = engine.TakeFinishedRunReports().Single();
        report.Error!.ShouldContain("read-only");
    }

    [Fact]
    public async Task A_failed_action_is_tried_again_until_the_attempts_are_used()
    {
        var (engine, store) = CreateEngine();
        _dispatcher.ConnectionRunning = false;
        var writeParameters = ActionParameters.Serialize(new WriteTagsParameters(
            [new WriteAssignment("PLC1\\Setpoint", "'1'")],
            null));
        var group = Group("WRITE", [Action("W", ActionType.WriteTags, writeParameters, attempts: 2)], onStartup: true);

        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Pending).ShouldBe(1);

        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Failed).ShouldBe(1);
        engine.TakeFinishedRunReports().Single().Attempts.ShouldBe(2);
    }

    [Fact]
    public async Task Runs_of_a_synchronization_queue_go_one_at_a_time_in_order()
    {
        var (engine, store) = CreateEngine();
        var group = Group(
            "ORDERED",
            [
                Action("FIRST", ActionType.LogToFile, LogParameters("order.log", "first"), sequence: 1, queue: "Q1"),
                Action("SECOND", ActionType.LogToFile, LogParameters("order.log", "second"), sequence: 2, queue: "Q1"),
            ],
            onStartup: true);

        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);
        File.ReadAllLines(Path.Combine(_directory, "logs", "order.log")).ShouldBe(["first"]);

        await engine.RunRoundAsync(CancellationToken.None);
        File.ReadAllLines(Path.Combine(_directory, "logs", "order.log")).ShouldBe(["first", "second"]);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(2);
    }

    [Fact]
    public async Task A_run_that_is_not_persistent_is_dropped_when_it_waits_too_long()
    {
        var (engine, store) = CreateEngine();
        _dispatcher.ConnectionRunning = false;
        var writeParameters = ActionParameters.Serialize(new WriteTagsParameters(
            [new WriteAssignment("PLC1\\Setpoint", "'1'")],
            null));
        var group = Group("WRITE", [Action("W", ActionType.WriteTags, writeParameters, attempts: 5)], onStartup: true);
        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Pending).ShouldBe(1);

        _time.Advance(TimeSpan.FromSeconds(120));
        await engine.RunRoundAsync(CancellationToken.None);

        store.CountWithStatus(ActionExecutionStatus.Abandoned).ShouldBe(1);
    }

    [Fact]
    public void Actions_that_need_the_MES_are_forwarded_and_the_answer_finishes_the_run()
    {
        var (engine, store) = CreateEngine();
        var andonParameters = ActionParameters.Serialize(new RaiseAndonParameters(Guid.NewGuid(), AndonCategory.Maintenance, "Stopped"));
        var group = Group("ANDON", [Action("CALL", ActionType.RaiseAndon, andonParameters, attempts: 2)], onStartup: true);
        engine.ApplyConfiguration(Configuration([group]));

        var forwarded = engine.TakeForwardedActions(10);
        forwarded.Count.ShouldBe(1);
        engine.TakeForwardedActions(10).Count.ShouldBe(0);

        // The upload failed: the run waits again and no attempt is used.
        engine.ReturnForwardedActions(forwarded);
        store.Find(forwarded[0].RunId)!.Attempts.ShouldBe(0);

        forwarded = engine.TakeForwardedActions(10);
        engine.ApplyForwardedResults([new EdgeForwardedActionResult(forwarded[0].RunId, true, null, "Andon call A-1")]);
        var run = store.Find(forwarded[0].RunId)!;
        run.Status.ShouldBe(ActionExecutionStatus.Succeeded);
        run.Result.ShouldBe("Andon call A-1");
        // The MES stored this run when it carried the action out, so it is not reported again.
        engine.TakeFinishedRunReports().ShouldBeEmpty();
    }

    [Fact]
    public async Task Finished_runs_are_reported_until_the_MES_confirms_them()
    {
        var (engine, _) = CreateEngine();
        var group = Group("S", [Action("LOG", ActionType.LogToFile, LogParameters("s.log", "s"))], onStartup: true);
        engine.ApplyConfiguration(Configuration([group]));
        await engine.RunRoundAsync(CancellationToken.None);

        var reports = engine.TakeFinishedRunReports();
        reports.Count.ShouldBe(1);
        reports[0].Status.ShouldBe(ActionExecutionStatus.Succeeded);
        engine.TakeFinishedRunReports().Count.ShouldBe(1);

        engine.ConfirmRunReports(reports);
        engine.TakeFinishedRunReports().ShouldBeEmpty();
    }

    [Fact]
    public async Task Queued_runs_survive_a_restart_and_an_interrupted_run_is_tried_again()
    {
        var (engine, store) = CreateEngine();
        var group = Group("S", [Action("LOG", ActionType.LogToFile, LogParameters("s.log", "s"), persistent: true)], onStartup: true);
        engine.ApplyConfiguration(Configuration([group]));
        var run = store.LoadDue(_time.GetUtcNow(), 10).Single();
        run.Start(_time.GetUtcNow());
        store.Update(run);
        _disposables.Remove(store);
        store.Dispose();

        // A new client process opens the same database.
        var (restartedEngine, restartedStore) = CreateEngine();
        restartedEngine.ApplyConfiguration(Configuration([group]));
        await restartedEngine.RunRoundAsync(CancellationToken.None);

        restartedStore.Find(run.RunId)!.Status.ShouldBe(ActionExecutionStatus.Succeeded);
    }

    [Fact]
    public async Task A_gateway_in_server_mode_runs_nothing()
    {
        var (engine, store) = CreateEngine();
        var group = Group("S", [Action("LOG", ActionType.LogToFile, LogParameters("s.log", "s"))], onStartup: true);

        engine.ApplyConfiguration(Configuration([group], mode: IntegratorExecutionMode.Server));
        await engine.RunRoundAsync(CancellationToken.None);

        engine.IsActive.ShouldBeFalse();
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(0);
    }

    [Fact]
    public async Task A_new_configuration_runs_the_refresh_groups()
    {
        var (engine, store) = CreateEngine();
        var refreshGroup = Group("R", [Action("LOG", ActionType.LogToFile, LogParameters("r.log", "refreshed"))]) with
        {
            ExecuteOnRefresh = true,
        };
        engine.ApplyConfiguration(Configuration([refreshGroup], version: 1));
        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(0);

        engine.ApplyConfiguration(Configuration([refreshGroup], version: 2));
        await engine.RunRoundAsync(CancellationToken.None);
        store.CountWithStatus(ActionExecutionStatus.Succeeded).ShouldBe(1);
    }
}
