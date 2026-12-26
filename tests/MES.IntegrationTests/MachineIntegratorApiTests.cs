using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Integrator;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>
/// End-to-end checks of the Machine Integrator: action groups on a gateway, triggers (point change with a
/// condition, interval, start-up, refresh, manual), the action queue with retries, formulas, and the permissions.
/// The gateway is played by the test, which posts uploads exactly as MES.EdgeGateway does.
/// </summary>
[Collection(nameof(ApiCollection))]
public class MachineIntegratorApiTests(MesApiFactory factory)
{
    private const string Machines = "/api/v1/machines";
    private const string Integrator = "/api/v1/integrator";

    private sealed record Fixture(
        HttpClient Engineer,
        HttpClient Supervisor,
        HttpClient Operator,
        HttpClient GatewayClient,
        Guid GatewayId,
        Guid ConnectionId,
        Guid MachineId,
        Guid RunTag,
        Guid GoodTag,
        Guid TempTag,
        Guid SetpointTag,
        int ConfigurationVersion);

    private async Task<Fixture> SetUpAsync(string suffix)
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, $"mig.engineer.{suffix}", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, $"mig.super.{suffix}", "ProductionSupervisor");
        await TestUsers.CreateAsync(admin, $"mig.operator.{suffix}", "Operator");
        await TestUsers.CreateAsync(admin, $"mig.qa.{suffix}", "QualityManager");
        var engineer = await factory.LoginAsync($"mig.engineer.{suffix}", TestUsers.Password);
        var supervisor = await factory.LoginAsync($"mig.super.{suffix}", TestUsers.Password);
        var operatorClient = await factory.LoginAsync($"mig.operator.{suffix}", TestUsers.Password);
        var quality = await factory.LoginAsync($"mig.qa.{suffix}", TestUsers.Password);

        var (_, _, plant, workCenter) = await ProductionApiTests.SetUpProductAsync(admin, quality, "MG" + suffix.ToUpperInvariant());
        var machine = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/machines",
            new { parentId = workCenter, code = "MIG-" + suffix.ToUpperInvariant(), name = "Integrator test machine" })))
            .GetProperty("id").GetGuid();
        var gateway = (await Ok(engineer.PostJsonAsync(
            $"{Machines}/gateways",
            new { plantId = plant, code = "GW-MIG-" + suffix.ToUpperInvariant(), name = "Integrator gateway" }))).GetProperty("id").GetGuid();
        var connection = await Ok(engineer.PostJsonAsync(
            $"{Machines}/connections",
            new
            {
                machineId = machine,
                edgeGatewayId = gateway,
                code = "PLC-" + suffix.ToUpperInvariant(),
                name = "Controller",
                protocol = "ModbusTcp",
                endpoint = "192.168.0.20",
                port = 502,
            }));
        var connectionId = connection.GetProperty("summary").GetProperty("id").GetGuid();
        var connectionUrl = $"{Machines}/connections/{connectionId}";
        var runTag = await AddTagAsync(engineer, connectionUrl, "RUN", "coil:0", "Boolean", "Read", null);
        var goodTag = await AddTagAsync(engineer, connectionUrl, "GOOD", "holding:0", "UInt32", "Read", "Counters");
        var tempTag = await AddTagAsync(engineer, connectionUrl, "TEMP", "holding:2", "Int16", "Read", null);
        var setpointTag = await AddTagAsync(engineer, connectionUrl, "SETPOINT", "holding:5", "Int16", "ReadWrite", null);

        var key = (await Ok(engineer.PostAsync($"{Machines}/gateways/{gateway}/key", null))).GetProperty("key").GetString()!;
        var gatewayClient = factory.CreateClient();
        gatewayClient.DefaultRequestHeaders.Add(EdgeProtocol.KeyHeader, key);
        var configuration = await Ok(gatewayClient.GetAsync("/" + EdgeProtocol.ConfigurationPath));
        var configurationVersion = configuration.GetProperty("configurationVersion").GetInt32();

        return new Fixture(
            engineer, supervisor, operatorClient, gatewayClient, gateway, connectionId, machine,
            runTag, goodTag, tempTag, setpointTag, configurationVersion);
    }

    private static string Alias(string suffix, string tagCode, string? group = null)
    {
        var connectionCode = "PLC-" + suffix.ToUpperInvariant();
        return group is null ? $"{connectionCode}\\{tagCode}" : $"{connectionCode}\\{group}\\{tagCode}";
    }

    // ---- point change with a condition ------------------------------------------------------------

    [Fact]
    public async Task A_point_change_runs_the_actions_when_the_condition_holds_and_not_when_it_does_not()
    {
        var fixture = await SetUpAsync("pc");
        var running = Alias("pc", "RUN");
        var good = Alias("pc", "GOOD", "Counters");
        var temp = Alias("pc", "TEMP");
        var setpoint = Alias("pc", "SETPOINT");

        var group = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId,
            code = "COUNT-LOG",
            name = "Log counter changes",
            isEnabled = true,
            executeOnPointChange = true,
            changeCondition = $"{{{running}}} == true",
            points = new object[]
            {
                new { tagId = fixture.GoodTag, isTrigger = true },
                new { tagId = fixture.RunTag, isTrigger = false },
                new { tagId = fixture.TempTag, isTrigger = false },
            },
        }));
        var groupId = group.GetProperty("summary").GetProperty("id").GetGuid();
        group.GetProperty("points").EnumerateArray().Select(point => point.GetProperty("alias").GetString())
            .ShouldContain(good);

        await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "LOG",
            name = "Write counter to file",
            sequence = 10,
            type = "LogToFile",
            isPersistent = false,
            maximumAttempts = 3,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new { fileName = "pc-counts.log", format = $"good={{{good}}} previous={{{good}.Previous}} temp={{{temp}}}" }),
        }));
        await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "SETPT",
            name = "Follow temperature",
            sequence = 20,
            type = "WriteTags",
            isPersistent = false,
            maximumAttempts = 3,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new
            {
                assignments = new[] { new { pointAlias = setpoint, valueFormula = $"{{{temp}}} + 5" } },
                reason = "Follow temperature",
            }),
        }));

        // First upload: the machine is running, the counter goes from nothing to 100.
        var start = DateTimeOffset.UtcNow.AddSeconds(-5);
        await UploadAsync(fixture, [Sample(fixture.RunTag, "true", start), Sample(fixture.TempTag, "20", start), Sample(fixture.GoodTag, "100", start.AddSeconds(1))]);

        var queued = await ExecutionsAsync(fixture.Engineer, groupId);
        queued.Count.ShouldBe(2);
        queued.ShouldAllBe(run => run.GetProperty("status").GetString() == "Pending" && run.GetProperty("trigger").GetString() == "PointChange");

        var result = await RunProcessorAsync();
        result.RunsSucceeded.ShouldBeGreaterThanOrEqualTo(2);

        var finished = await ExecutionsAsync(fixture.Engineer, groupId);
        finished.ShouldAllBe(run => run.GetProperty("status").GetString() == "Succeeded");
        var logFile = Path.Combine(MesApiFactory.IntegratorLogDirectory, "pc-counts.log");
        (await File.ReadAllTextAsync(logFile)).ShouldContain("good=100 previous= temp=20");

        // The write became a command for the gateway, with the value calculated by the formula (20 + 5).
        var nextUpload = await UploadAsync(fixture, []);
        var writeCommands = nextUpload.GetProperty("writeCommands").EnumerateArray().ToList();
        writeCommands.ShouldContain(command => command.GetProperty("tagId").GetGuid() == fixture.SetpointTag
            && command.GetProperty("value").GetString() == "25");

        // Second upload: the machine stopped, so the counter change does not run the group.
        var later = DateTimeOffset.UtcNow.AddSeconds(-3);
        await UploadAsync(fixture, [Sample(fixture.RunTag, "false", later), Sample(fixture.GoodTag, "101", later.AddSeconds(1))]);
        (await ExecutionsAsync(fixture.Engineer, groupId)).Count.ShouldBe(2);
        var detail = await Ok(fixture.Engineer.GetAsync($"{Integrator}/action-groups/{groupId}"));
        detail.GetProperty("conditionFalseCount").GetInt64().ShouldBe(1);

        // Values replayed from the gateway buffer after a long outage do not trigger anything.
        var old = DateTimeOffset.UtcNow.AddMinutes(-30);
        await UploadAsync(fixture, [Sample(fixture.RunTag, "true", old), Sample(fixture.GoodTag, "102", old.AddSeconds(1))]);
        (await ExecutionsAsync(fixture.Engineer, groupId)).Count.ShouldBe(2);
    }

    // ---- time based triggers, queue, retries ----------------------------------------------------

    [Fact]
    public async Task Interval_startup_refresh_and_manual_triggers_run_and_failed_runs_are_retried()
    {
        var fixture = await SetUpAsync("tm");
        var temp = Alias("tm", "TEMP");
        var start = DateTimeOffset.UtcNow.AddSeconds(-5);
        await UploadAsync(fixture, [Sample(fixture.TempTag, "42", start)]);

        var group = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId,
            code = "TIMED",
            name = "Timed group",
            isEnabled = true,
            executeOnStartup = true,
            executeOnRefresh = true,
            intervalSeconds = 1,
            intervalCondition = $"{{{temp}}} > 40",
            points = new object[] { new { tagId = fixture.TempTag, isTrigger = false } },
        }));
        var groupId = group.GetProperty("summary").GetProperty("id").GetGuid();
        await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "LOG",
            name = "Log",
            sequence = 10,
            type = "LogToFile",
            maximumAttempts = 1,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new { fileName = "tm.log", format = $"temp={{{temp}}}" }),
        }));
        // This action cannot succeed: the process does not exist. It gets two attempts.
        await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "PROC",
            name = "Start a process",
            sequence = 20,
            type = "InvokeProcess",
            synchronizationQueue = "TM-QUEUE",
            maximumAttempts = 2,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new { processCode = "NO-SUCH-PROCESS", inputs = new Dictionary<string, string> { ["temperature"] = $"{{{temp}}}" } }),
        }));

        // The first round of a host start runs the start-up groups.
        await RunProcessorAsync(firstRound: true);
        var afterStartup = await ExecutionsAsync(fixture.Engineer, groupId);
        afterStartup.Count(run => run.GetProperty("trigger").GetString() == "Startup").ShouldBe(2);
        afterStartup.Single(run => run.GetProperty("actionCode").GetString() == "LOG").GetProperty("status").GetString().ShouldBe("Succeeded");
        // The process action failed its first attempt and waits for the second.
        var processRun = afterStartup.Single(run => run.GetProperty("actionCode").GetString() == "PROC");
        processRun.GetProperty("status").GetString().ShouldBe("Pending");
        processRun.GetProperty("attempts").GetInt32().ShouldBe(1);
        processRun.GetProperty("error").GetString()!.ShouldContain("NO-SUCH-PROCESS");

        await RunProcessorAsync();
        var failed = (await ExecutionsAsync(fixture.Engineer, groupId)).Single(run =>
            run.GetProperty("actionCode").GetString() == "PROC" && run.GetProperty("trigger").GetString() == "Startup");
        failed.GetProperty("status").GetString().ShouldBe("Failed");
        failed.GetProperty("attempts").GetInt32().ShouldBe(2);

        // A person can put the failed run back in the queue; operators may not.
        var failedId = failed.GetProperty("id").GetGuid();
        (await fixture.Operator.PostAsync($"{Integrator}/executions/{failedId}/retry", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Ok(fixture.Supervisor.PostAsync($"{Integrator}/executions/{failedId}/retry", null)))
            .GetProperty("status").GetString().ShouldBe("Pending");

        // Interval: the group waits one full interval, then runs while the condition holds.
        await Task.Delay(1300);
        await RunProcessorAsync();
        await Task.Delay(1300);
        await RunProcessorAsync();
        (await ExecutionsAsync(fixture.Engineer, groupId))
            .Count(run => run.GetProperty("trigger").GetString() == "Interval" && run.GetProperty("actionCode").GetString() == "LOG")
            .ShouldBeGreaterThanOrEqualTo(1);

        // Refresh and manual runs.
        var refresh = await Ok(fixture.Engineer.PostAsync($"{Integrator}/gateways/{fixture.GatewayId}/refresh", null));
        refresh.GetProperty("groupsTriggered").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        (await fixture.Operator.PostAsync($"{Integrator}/action-groups/{groupId}/run", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Ok(fixture.Supervisor.PostAsync($"{Integrator}/action-groups/{groupId}/run", null)))
            .GetProperty("runsQueued").GetInt32().ShouldBe(1);
        var triggers = (await ExecutionsAsync(fixture.Engineer, groupId)).Select(run => run.GetProperty("trigger").GetString()).Distinct().ToList();
        triggers.ShouldContain("Refresh");
        triggers.ShouldContain("Manual");

        // The gateway learns that its configuration changed.
        var configuration = await Ok(fixture.GatewayClient.GetAsync("/" + EdgeProtocol.ConfigurationPath));
        configuration.GetProperty("configurationVersion").GetInt32().ShouldBeGreaterThan(fixture.ConfigurationVersion);
    }

    [Fact]
    public async Task Actions_of_one_synchronization_queue_run_one_at_a_time_in_order()
    {
        var fixture = await SetUpAsync("qu");
        var temp = Alias("qu", "TEMP");
        await UploadAsync(fixture, [Sample(fixture.TempTag, "10", DateTimeOffset.UtcNow.AddSeconds(-5))]);
        var group = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId,
            code = "QUEUED",
            name = "Queued group",
            isEnabled = true,
            points = new object[] { new { tagId = fixture.TempTag, isTrigger = false } },
        }));
        var groupId = group.GetProperty("summary").GetProperty("id").GetGuid();
        foreach (var (code, sequence) in new[] { ("FIRST", 10), ("SECOND", 20), ("THIRD", 30) })
        {
            await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
            {
                code,
                name = code,
                sequence,
                type = "LogToFile",
                synchronizationQueue = "serial",
                isPersistent = true,
                maximumAttempts = 1,
                retryDelaySeconds = 0,
                isEnabled = true,
                parametersJson = Json(new { fileName = "queue.log", format = code }),
            }));
        }
        await Ok(fixture.Supervisor.PostAsync($"{Integrator}/action-groups/{groupId}/run", null));

        // One run of a queue per round, oldest first.
        var logFile = Path.Combine(MesApiFactory.IntegratorLogDirectory, "queue.log");
        if (File.Exists(logFile))
        {
            File.Delete(logFile);
        }
        for (var round = 0; round < 3; round++)
        {
            await RunProcessorAsync();
            (await File.ReadAllLinesAsync(logFile)).Length.ShouldBe(round + 1);
        }
        (await File.ReadAllLinesAsync(logFile)).ShouldBe(["FIRST", "SECOND", "THIRD"]);
    }

    // ---- configuration checks, permissions, export and import ------------------------------------

    [Fact]
    public async Task Configuration_is_checked_and_protected_and_can_be_copied_exported_and_imported()
    {
        var fixture = await SetUpAsync("cf");
        var temp = Alias("cf", "TEMP");
        var good = Alias("cf", "GOOD", "Counters");

        var request = new
        {
            edgeGatewayId = fixture.GatewayId,
            code = "CHECKED",
            name = "Checked group",
            isEnabled = true,
            points = new object[] { new { tagId = fixture.TempTag, isTrigger = false } },
        };
        (await fixture.Operator.PostJsonAsync($"{Integrator}/action-groups", request)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await fixture.Supervisor.PostJsonAsync($"{Integrator}/action-groups", request)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var group = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", request));
        var groupId = group.GetProperty("summary").GetProperty("id").GetGuid();
        (await fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", request)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // A point change trigger needs a trigger point; a condition needs its trigger.
        (await fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId, code = "BAD1", name = "x", isEnabled = true, executeOnPointChange = true,
            points = new object[] { new { tagId = fixture.TempTag, isTrigger = false } },
        })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId, code = "BAD2", name = "x", isEnabled = true, intervalCondition = "true",
            points = new object[] { new { tagId = fixture.TempTag, isTrigger = false } },
        })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        async Task<HttpStatusCode> AddActionAsync(string code, string type, object parameters)
        {
            var response = await fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
            {
                code, name = code, sequence = 10, type, maximumAttempts = 1, retryDelaySeconds = 0, isEnabled = true,
                parametersJson = Json(parameters),
            });
            return response.StatusCode;
        }

        // Mistakes are found when saving: a wrong formula, a point outside the group, a read-only target,
        // a log file outside the log folder.
        (await AddActionAsync("A1", "WriteTags", new { assignments = new[] { new { pointAlias = Alias("cf", "SETPOINT"), valueFormula = "1 +" } } }))
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await AddActionAsync("A2", "LogToFile", new { fileName = "x.log", format = $"{{{good}}}" }))
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await AddActionAsync("A3", "WriteTags", new { assignments = new[] { new { pointAlias = temp, valueFormula = "1" } } }))
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await AddActionAsync("A4", "LogToFile", new { fileName = "../escape.log", format = "x" }))
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await AddActionAsync("A5", "LogToFile", new { fileName = "ok.log", format = $"{{{temp}}}" }))
            .ShouldBe(HttpStatusCode.OK);

        // A point used by an action group cannot be removed from its connection.
        (await fixture.Engineer.DeleteAsync($"{Machines}/connections/{fixture.ConnectionId}/tags/{fixture.TempTag}"))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Formula tester: the current value and an override.
        await UploadAsync(fixture, [Sample(fixture.TempTag, "30", DateTimeOffset.UtcNow.AddSeconds(-2))]);
        var test = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/formulas/test", new
        {
            edgeGatewayId = fixture.GatewayId,
            formula = $"{{{temp}}} * 2",
        }));
        test.GetProperty("result").GetString().ShouldBe("60");
        var overridden = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/formulas/test", new
        {
            edgeGatewayId = fixture.GatewayId,
            formula = $"{{{temp}}} * 2",
            overrides = new Dictionary<string, string> { [temp] = "7" },
        }));
        overridden.GetProperty("result").GetString().ShouldBe("14");
        var invalid = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/formulas/test", new
        {
            edgeGatewayId = fixture.GatewayId,
            formula = "1 +",
        }));
        invalid.GetProperty("isValid").GetBoolean().ShouldBeFalse();

        // Copy: the copy is switched off. Export and import into the same gateway skips codes that exist.
        var copy = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/duplicate", new { newCode = "CHECKED-COPY" }));
        copy.GetProperty("summary").GetProperty("isEnabled").GetBoolean().ShouldBeFalse();
        copy.GetProperty("actions").GetArrayLength().ShouldBe(1);

        var exported = await Ok(fixture.Engineer.GetAsync($"{Integrator}/gateways/{fixture.GatewayId}/export"));
        exported.GetProperty("actionGroups").GetArrayLength().ShouldBeGreaterThanOrEqualTo(2);
        var importResponse = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/gateways/{fixture.GatewayId}/import", exported));
        importResponse.GetProperty("imported").GetInt32().ShouldBe(0);
        importResponse.GetProperty("skipped").GetInt32().ShouldBeGreaterThanOrEqualTo(2);

        // Imported groups start switched off.
        var renamed = JsonSerializer.Deserialize<ActionGroupExportDocument>(exported.GetRawText(), MesApiFactory.Json)!;
        var document = renamed with
        {
            ActionGroups = renamed.ActionGroups.Where(exportedGroup => exportedGroup.Code == "CHECKED")
                .Select(exportedGroup => exportedGroup with { Code = "IMPORTED" }).ToList(),
        };
        var imported = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/gateways/{fixture.GatewayId}/import", document));
        imported.GetProperty("imported").GetInt32().ShouldBe(1);
        var list = await Ok(fixture.Engineer.GetAsync($"{Integrator}/action-groups?gatewayId={fixture.GatewayId}"));
        list.EnumerateArray().Single(summary => summary.GetProperty("code").GetString() == "IMPORTED")
            .GetProperty("isEnabled").GetBoolean().ShouldBeFalse();

        // Deleting a group removes it from the list.
        (await fixture.Engineer.DeleteAsync($"{Integrator}/action-groups/{groupId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await fixture.Engineer.GetAsync($"{Integrator}/action-groups/{groupId}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Monitoring: summary and tree.
        var tree = await Ok(fixture.Operator.GetAsync($"{Integrator}/tree"));
        tree.EnumerateArray().ShouldContain(node => node.GetProperty("kind").GetString() == "Gateway");
        (await Ok(fixture.Operator.GetAsync($"{Integrator}/summary"))).GetProperty("actionGroupCount").GetInt32().ShouldBeGreaterThan(0);
    }

    // ---- Machine Integrator client (edge mode) ------------------------------------------------------

    [Fact]
    public async Task A_gateway_in_edge_mode_gets_its_groups_reports_its_runs_and_has_actions_carried_out_by_the_MES()
    {
        var fixture = await SetUpAsync("ed");
        var good = Alias("ed", "GOOD", "Counters");

        var group = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups", new
        {
            edgeGatewayId = fixture.GatewayId,
            code = "EDGE-GROUP",
            name = "Runs on the edge",
            isEnabled = true,
            executeOnPointChange = true,
            points = new object[] { new { tagId = fixture.GoodTag, isTrigger = true } },
        }));
        var groupId = group.GetProperty("summary").GetProperty("id").GetGuid();
        var logAction = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "LOG",
            name = "Log",
            sequence = 10,
            type = "LogToFile",
            isPersistent = true,
            maximumAttempts = 3,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new { fileName = "edge.log", format = $"good={{{good}}}" }),
        }));
        var andonAction = await Ok(fixture.Engineer.PostJsonAsync($"{Integrator}/action-groups/{groupId}/actions", new
        {
            code = "CALL",
            name = "Andon",
            sequence = 20,
            type = "RaiseAndon",
            isPersistent = true,
            maximumAttempts = 3,
            retryDelaySeconds = 0,
            isEnabled = true,
            parametersJson = Json(new { machineId = fixture.MachineId, category = "Maintenance", messageTemplate = $"Counter {{{good}}}" }),
        }));
        var logActionId = ActionIdOf(logAction, "LOG");
        var andonActionId = ActionIdOf(andonAction, "CALL");

        // Switch the gateway to the Machine Integrator client: it now gets the groups in its configuration.
        var gatewayList = await Ok(fixture.Engineer.GetAsync($"{Machines}/gateways"));
        var gateway = gatewayList.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == fixture.GatewayId);
        await Ok(fixture.Engineer.PutJsonAsync($"{Machines}/gateways/{fixture.GatewayId}", new
        {
            plantId = gateway.GetProperty("plantId").GetGuid(),
            code = gateway.GetProperty("code").GetString(),
            name = gateway.GetProperty("name").GetString(),
            description = (string?)null,
            version = gateway.GetProperty("version").GetGuid(),
            integratorMode = "Edge",
        }));
        var configuration = await Ok(fixture.GatewayClient.GetAsync("/" + EdgeProtocol.ConfigurationPath));
        configuration.GetProperty("integratorMode").GetString().ShouldBe("Edge");
        var edgeGroup = configuration.GetProperty("actionGroups").EnumerateArray().Single();
        edgeGroup.GetProperty("code").GetString().ShouldBe("EDGE-GROUP");
        edgeGroup.GetProperty("actions").GetArrayLength().ShouldBe(2);
        edgeGroup.GetProperty("points").EnumerateArray().Single().GetProperty("alias").GetString().ShouldBe(good);

        // The MES no longer triggers the group when values arrive, and a manual run from the MES is refused.
        await UploadAsync(fixture, [Sample(fixture.GoodTag, "7", DateTimeOffset.UtcNow.AddSeconds(-2))]);
        (await ExecutionsAsync(fixture.Engineer, groupId)).Count.ShouldBe(0);
        (await fixture.Supervisor.PostAsync($"{Integrator}/action-groups/{groupId}/run", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // The client reports a finished log run, a failed one, and asks the MES to raise an Andon call.
        var now = DateTimeOffset.UtcNow;
        var snapshot = ExecutionSnapshot.ToJson([new PointReading(good, TagDataType.UInt32, "7", TagQuality.Good, now, null)]);
        var succeededRunId = Guid.NewGuid();
        var failedRunId = Guid.NewGuid();
        var andonRunId = Guid.NewGuid();
        var upload = new EdgeUpload(
            Guid.NewGuid(), "test-client", "edge-host", fixture.ConfigurationVersion, 0, 0, null, [], [], [],
            [
                RunReport(succeededRunId, groupId, logActionId, "LOG", ActionExecutionStatus.Succeeded, now, null, "edge.log"),
                RunReport(failedRunId, groupId, logActionId, "LOG", ActionExecutionStatus.Failed, now, "disk full", null),
            ],
            [new EdgeForwardedAction(andonRunId, groupId, andonActionId, 20, ActionTrigger.PointChange, fixture.GoodTag, null, true, 3, snapshot, now)]);
        var response = await Ok(fixture.GatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, upload, MesApiFactory.Json));
        var forwardedResult = response.GetProperty("forwardedResults").EnumerateArray().Single();
        forwardedResult.GetProperty("succeeded").GetBoolean().ShouldBeTrue();
        forwardedResult.GetProperty("result").GetString()!.ShouldStartWith("Andon call");

        // Asking again with the same run id does not raise a second Andon call.
        var repeated = await Ok(fixture.GatewayClient.PostAsJsonAsync(
            "/" + EdgeProtocol.UploadPath,
            upload with { BatchId = Guid.NewGuid() },
            MesApiFactory.Json));
        repeated.GetProperty("forwardedResults").EnumerateArray().Single().GetProperty("result").GetString()
            .ShouldBe(forwardedResult.GetProperty("result").GetString());
        var runs = await ExecutionsAsync(fixture.Engineer, groupId);
        runs.Count.ShouldBe(3);
        runs.Count(run => run.GetProperty("status").GetString() == "Succeeded").ShouldBe(2);

        // Event log: searchable and filterable.
        var errors = await Ok(fixture.Operator.GetAsync($"{Integrator}/events?actionGroupId={groupId}&status=Error"));
        errors.EnumerateArray().Single().GetProperty("description").GetString()!.ShouldContain("disk full");
        var searched = await Ok(fixture.Operator.GetAsync($"{Integrator}/events?actionGroupId={groupId}&text=Andon"));
        searched.EnumerateArray().ShouldNotBeEmpty();

        // Queue tools: statistics, retry all failed, purge.
        var statistics = await Ok(fixture.Operator.GetAsync($"{Integrator}/executions/statistics"));
        statistics.GetProperty("totalCount").GetInt32().ShouldBeGreaterThanOrEqualTo(3);
        (await fixture.Operator.PostJsonAsync($"{Integrator}/executions/retry-failed", new { })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var retried = await Ok(fixture.Supervisor.PostJsonAsync($"{Integrator}/executions/retry-failed", new { actionGroupId = groupId }));
        retried.GetProperty("affectedCount").GetInt32().ShouldBe(1);
        var purged = await Ok(fixture.Supervisor.PostJsonAsync(
            $"{Integrator}/executions/purge",
            new { actionGroupId = groupId, includeFinished = true, includePending = true }));
        purged.GetProperty("affectedCount").GetInt32().ShouldBe(3);
        (await ExecutionsAsync(fixture.Engineer, groupId)).Count.ShouldBe(0);
    }

    private static Guid ActionIdOf(JsonElement groupDetail, string actionCode)
    {
        return groupDetail.GetProperty("actions").EnumerateArray()
            .Single(action => action.GetProperty("code").GetString() == actionCode)
            .GetProperty("id").GetGuid();
    }

    private static EdgeActionRunReport RunReport(
        Guid runId,
        Guid groupId,
        Guid actionId,
        string actionCode,
        ActionExecutionStatus status,
        DateTimeOffset at,
        string? error,
        string? result)
    {
        return new EdgeActionRunReport(
            runId, groupId, actionId, "EDGE-GROUP", actionCode, 10, ActionTrigger.PointChange, null, null, true, 3,
            "[]", status, 1, at.AddSeconds(-2), at.AddSeconds(-1), at, error, result);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private static string Json(object value) => JsonSerializer.Serialize(value, MesApiFactory.Json);

    private async Task<ActionProcessorResult> RunProcessorAsync(bool firstRound = false)
    {
        using var scope = factory.Services.CreateScope();
        var tenantScope = scope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
        var tenantId = (await tenantScope.ActiveTenantIdsAsync()).First();
        tenantScope.Enter(tenantId, "system:test");
        var processor = scope.ServiceProvider.GetRequiredService<IActionProcessor>();
        return await processor.RunAsync(firstRound, includeHousekeeping: false);
    }

    private static async Task<List<JsonElement>> ExecutionsAsync(HttpClient client, Guid groupId)
    {
        var runs = await Ok(client.GetAsync($"{Integrator}/executions?actionGroupId={groupId}&take=100"));
        return runs.EnumerateArray().ToList();
    }

    private async Task<JsonElement> UploadAsync(Fixture fixture, EdgeSample[] samples)
    {
        var connectionReport = new EdgeConnectionReport(fixture.ConnectionId, ConnectionState.Connected, null, 0, DateTimeOffset.UtcNow);
        var upload = new EdgeUpload(
            Guid.NewGuid(), "test-agent", "test-host", fixture.ConfigurationVersion, 0, 0, null, samples, [connectionReport], []);
        return await Ok(fixture.GatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, upload, MesApiFactory.Json));
    }

    private static EdgeSample Sample(Guid tagId, string value, DateTimeOffset timestampUtc)
    {
        return new EdgeSample(tagId, value, TagQuality.Good, timestampUtc);
    }

    private static async Task<Guid> AddTagAsync(
        HttpClient client,
        string connectionUrl,
        string code,
        string address,
        string dataType,
        string access,
        string? pointGroup)
    {
        var connection = await Ok(client.PostJsonAsync(
            $"{connectionUrl}/tags",
            new { code, name = code, address, dataType, access, role = "None", pointGroup }));
        return connection
            .GetProperty("tags")
            .EnumerateArray()
            .Single(tag => tag.GetProperty("code").GetString() == code)
            .GetProperty("id")
            .GetGuid();
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return default;
        }
        return await response.JsonAsync();
    }
}
