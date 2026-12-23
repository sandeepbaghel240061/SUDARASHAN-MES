using MES.Domain.Common;
using MES.Domain.Machines;
using MES.MachineIntegration.Integrator;

namespace MES.UnitTests.Integrator;

public sealed class ActionGroupTests
{
    private static ActionGroupSettings Settings(
        string code = "COUNT-LOG",
        int? intervalSeconds = null,
        string? intervalCondition = null,
        bool onPointChange = false,
        string? changeCondition = null) => new(
        code,
        "Count log",
        null,
        true,
        ExecuteOnStartup: false,
        ExecuteOnShutdown: false,
        ExecuteOnRefresh: false,
        intervalSeconds,
        intervalCondition,
        onPointChange,
        changeCondition);

    private static ActionSettings LogAction(string code = "LOG", int sequence = 10) => new(
        code,
        "Write log line",
        null,
        sequence,
        ActionType.LogToFile,
        SynchronizationQueue: null,
        IsPersistent: false,
        MaximumAttempts: 3,
        RetryDelaySeconds: 5,
        IsEnabled: true,
        ActionParameters.Serialize(new LogToFileParameters("counts.log", "{PLC1\\GOOD}")));

    [Fact]
    public void A_group_normalizes_its_code_and_keeps_its_triggers()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings(code: " count-log ", intervalSeconds: 30, intervalCondition: "{PLC1\\RUN}"));

        group.Code.ShouldBe("COUNT-LOG");
        group.IntervalSeconds.ShouldBe(30);
        group.HasAnyTrigger.ShouldBeTrue();
    }

    [Fact]
    public void An_interval_below_one_second_is_rejected()
    {
        Should.Throw<DomainException>(() => new ActionGroup(Guid.NewGuid(), Settings(intervalSeconds: 0)));
    }

    [Fact]
    public void A_condition_needs_its_trigger()
    {
        Should.Throw<DomainException>(() => new ActionGroup(Guid.NewGuid(), Settings(intervalCondition: "true")));
        Should.Throw<DomainException>(() => new ActionGroup(Guid.NewGuid(), Settings(changeCondition: "true")));
    }

    [Fact]
    public void A_group_that_runs_on_point_change_needs_a_trigger_point()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings(onPointChange: true));
        var tagId = Guid.NewGuid();

        Should.Throw<DomainException>(() => group.SetPoints([new ActionGroupPointSettings(tagId, IsTrigger: false)]));

        group.SetPoints([new ActionGroupPointSettings(tagId, IsTrigger: true)]);
        group.Points.Count.ShouldBe(1);
        group.Points[0].IsTrigger.ShouldBeTrue();
    }

    [Fact]
    public void A_point_can_be_added_once()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings());
        var tagId = Guid.NewGuid();

        Should.Throw<DomainException>(() => group.SetPoints(
            [new ActionGroupPointSettings(tagId, false), new ActionGroupPointSettings(tagId, true)]));
    }

    [Fact]
    public void Replacing_points_keeps_the_rows_of_points_that_stay()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings());
        var stays = Guid.NewGuid();
        var leaves = Guid.NewGuid();
        group.SetPoints([new ActionGroupPointSettings(stays, false), new ActionGroupPointSettings(leaves, false)]);
        var rowThatStays = group.Points.First(point => point.TagId == stays);

        var arrives = Guid.NewGuid();
        group.SetPoints([new ActionGroupPointSettings(stays, true), new ActionGroupPointSettings(arrives, false)]);

        group.Points.Count.ShouldBe(2);
        group.Points.First(point => point.TagId == stays).ShouldBeSameAs(rowThatStays);
        rowThatStays.IsTrigger.ShouldBeTrue();
        group.Points.Any(point => point.TagId == leaves).ShouldBeFalse();
    }

    [Fact]
    public void Action_codes_are_unique_within_a_group()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings());
        group.AddAction(LogAction("LOG"));

        Should.Throw<DomainException>(() => group.AddAction(LogAction("log")));
        group.Actions.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Attempts_must_be_between_one_and_twenty(int attempts)
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings());

        Should.Throw<DomainException>(() => group.AddAction(LogAction() with { MaximumAttempts = attempts }));
    }

    [Fact]
    public void Synchronization_queue_names_are_upper_case()
    {
        var group = new ActionGroup(Guid.NewGuid(), Settings());

        var action = group.AddAction(LogAction() with { SynchronizationQueue = " erp-feed " });

        action.SynchronizationQueue.ShouldBe("ERP-FEED");
    }
}

public sealed class ActionExecutionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);

    private static ActionExecution NewRun(int maximumAttempts) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "LOG", "GROUP", 10, ActionTrigger.Interval, null, null, false,
        maximumAttempts, "[]", Now);

    [Fact]
    public void A_new_run_is_pending_and_due_at_once()
    {
        var run = NewRun(3);

        run.Status.ShouldBe(ActionExecutionStatus.Pending);
        run.NextAttemptAtUtc.ShouldBe(Now);
        run.IsFinished.ShouldBeFalse();
    }

    [Fact]
    public void A_failure_before_the_last_attempt_schedules_a_retry()
    {
        var run = NewRun(3);
        run.Start(Now);

        run.Fail(Now, "boom", 30);

        run.Status.ShouldBe(ActionExecutionStatus.Pending);
        run.NextAttemptAtUtc.ShouldBe(Now.AddSeconds(30));
        run.Error.ShouldBe("boom");
    }

    [Fact]
    public void The_last_failed_attempt_ends_the_run()
    {
        var run = NewRun(2);
        run.Start(Now);
        run.Fail(Now, "first", 0);
        run.Start(Now);

        run.Fail(Now.AddSeconds(1), "second", 0);

        run.Status.ShouldBe(ActionExecutionStatus.Failed);
        run.Attempts.ShouldBe(2);
        run.IsFinished.ShouldBeTrue();
        run.CompletedAtUtc.ShouldBe(Now.AddSeconds(1));
    }

    [Fact]
    public void Success_clears_the_previous_error()
    {
        var run = NewRun(3);
        run.Start(Now);
        run.Fail(Now, "boom", 0);
        run.Start(Now);

        run.Succeed(Now, "process instance PI-1");

        run.Status.ShouldBe(ActionExecutionStatus.Succeeded);
        run.Error.ShouldBeNull();
        run.Result.ShouldBe("process instance PI-1");
    }

    [Fact]
    public void A_failed_run_can_be_requeued_with_fresh_attempts()
    {
        var run = NewRun(1);
        run.Start(Now);
        run.Fail(Now, "boom", 0);

        run.Requeue(Now.AddMinutes(5));

        run.Status.ShouldBe(ActionExecutionStatus.Pending);
        run.Attempts.ShouldBe(0);
        run.CompletedAtUtc.ShouldBeNull();
        run.Error.ShouldBeNull();
        run.NextAttemptAtUtc.ShouldBe(Now.AddMinutes(5));
    }
}

public sealed class ActionParametersTests
{
    [Fact]
    public void Log_file_names_must_be_plain_names()
    {
        ActionParameters.ValidateLogFileName("line1-counts.log");

        foreach (var badName in new[] { "../x.log", "a/b.log", "a\\b.log", "C:x.log", ".hidden", "a..b", "", "x|y" })
        {
            Should.Throw<DomainException>(() => ActionParameters.ValidateLogFileName(badName), badName);
        }
    }

    [Fact]
    public void Validation_returns_the_points_an_action_reads()
    {
        var json = ActionParameters.Serialize(new LogToFileParameters("c.log", "{A\\X} and {A\\Y.Quality}"));

        var (_, aliases) = ActionParameters.Validate(ActionType.LogToFile, json);

        aliases.ShouldBe(["A\\X", "A\\Y"]);
    }

    [Fact]
    public void A_write_action_reports_formula_points_but_not_its_targets()
    {
        var json = ActionParameters.Serialize(new WriteTagsParameters(
            [new WriteAssignment("A\\SETPOINT", "{A\\TEMP} + 5")],
            "adjust"));

        var (_, aliases) = ActionParameters.Validate(ActionType.WriteTags, json);

        aliases.ShouldBe(["A\\TEMP"]);
    }

    [Fact]
    public void A_wrong_formula_is_reported_as_a_domain_error()
    {
        var json = ActionParameters.Serialize(new WriteTagsParameters([new WriteAssignment("A\\SETPOINT", "1 +")], null));

        Should.Throw<DomainException>(() => ActionParameters.Validate(ActionType.WriteTags, json));
    }

    [Fact]
    public void An_andon_action_needs_a_machine_and_a_message()
    {
        var withoutMachine = ActionParameters.Serialize(new RaiseAndonParameters(Guid.Empty, AndonCategory.Maintenance, "stop"));
        Should.Throw<DomainException>(() => ActionParameters.Validate(ActionType.RaiseAndon, withoutMachine));

        var valid = ActionParameters.Serialize(new RaiseAndonParameters(Guid.NewGuid(), AndonCategory.Maintenance, "stop {A\\X}"));
        ActionParameters.Validate(ActionType.RaiseAndon, valid).PointAliases.ShouldBe(["A\\X"]);
    }

    [Fact]
    public void Parameters_that_are_not_json_are_rejected()
    {
        Should.Throw<DomainException>(() => ActionParameters.Validate(ActionType.LogToFile, "not json"));
    }
}
