using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;

namespace MES.IntegrationTests;

/// <summary>
/// End-to-end checks of Phase 5 (machine integration): gateway keys, remote configuration, uploads that update live
/// values and machine state, alarms with Andon calls, handshakes, production counting, write commands and Andon.
/// The gateway is played by the test, which posts uploads exactly as MES.EdgeGateway does.
/// </summary>
[Collection(nameof(ApiCollection))]
public class MachineApiTests(MesApiFactory factory)
{
    private const string Machines = "/api/v1/machines";
    private const string Andon = "/api/v1/andon";
    private const string Production = "/api/v1/production";

    [Fact]
    public async Task Gateway_upload_drives_live_state_alarms_andon_handshakes_and_production_counts()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "mach.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "mach.operator", "Operator");
        await TestUsers.CreateAsync(admin, "mach.maint", "MaintenanceTechnician");
        await TestUsers.CreateAsync(admin, "mach.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "mach.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "mach.super", "ProductionSupervisor");
        var engineer = await factory.LoginAsync("mach.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("mach.operator", TestUsers.Password);
        var maintenance = await factory.LoginAsync("mach.maint", TestUsers.Password);
        var planner = await factory.LoginAsync("mach.planner", TestUsers.Password);
        var quality = await factory.LoginAsync("mach.qa", TestUsers.Password);
        var supervisor = await factory.LoginAsync("mach.super", TestUsers.Password);

        var (product, _, plant, workCenter) = await ProductionApiTests.SetUpProductAsync(admin, quality, "MI");
        var machine = (await Ok(admin.PostJsonAsync(
            "/api/v1/organization/machines",
            new { parentId = workCenter, code = "CNC-MI1", name = "Machine integration test CNC" })))
            .GetProperty("id").GetGuid();

        // Configuration: operators may not configure machines; engineers may.
        (await operatorClient.PostJsonAsync($"{Machines}/gateways", new { plantId = plant, code = "GW-X", name = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var gateway = (await Ok(engineer.PostJsonAsync(
            $"{Machines}/gateways",
            new { plantId = plant, code = "GW-MI1", name = "Line 1 gateway" }))).GetProperty("id").GetGuid();
        var connection = await Ok(engineer.PostJsonAsync(
            $"{Machines}/connections",
            new
            {
                machineId = machine,
                edgeGatewayId = gateway,
                code = "PLC-MI1",
                name = "CNC controller",
                protocol = "ModbusTcp",
                endpoint = "192.168.0.10",
                port = 502,
                autoReportProduction = true
            }));
        var connectionId = connection.GetProperty("summary").GetProperty("id").GetGuid();
        var connectionUrl = $"{Machines}/connections/{connectionId}";
        var runningTag = await AddTagAsync(engineer, connectionUrl, "RUN", "coil:0", "Boolean", "Read", "Running");
        var goodTag = await AddTagAsync(engineer, connectionUrl, "GOOD", "holding:0", "UInt32", "Read", "GoodCount");
        var temperatureTag = await AddTagAsync(engineer, connectionUrl, "TEMP", "holding:2", "Int16", "Read", "None", historized: true);
        var triggerTag = await AddTagAsync(engineer, connectionUrl, "PART-READY", "holding:3", "Int16", "Read", "None");
        var acknowledgeTag = await AddTagAsync(engineer, connectionUrl, "PART-ACK", "holding:4", "Int16", "ReadWrite", "None");
        var speedTag = await AddTagAsync(engineer, connectionUrl, "SPEED", "holding:5", "Int16", "ReadWrite", "None");

        // Only one tag may have a given role on a connection; planned protocols cannot be used.
        (await engineer.PostJsonAsync(
            $"{connectionUrl}/tags",
            new { code = "RUN2", name = "RUN2", address = "coil:1", dataType = "Boolean", access = "Read", role = "Running" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await engineer.PostJsonAsync(
            $"{Machines}/connections",
            new { machineId = machine, edgeGatewayId = gateway, code = "SECS", name = "x", protocol = "SecsGem", endpoint = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        await Ok(engineer.PostJsonAsync(
            $"{connectionUrl}/alarm-rules",
            new
            {
                code = "OVERTEMP",
                tagId = temperatureTag,
                condition = "GreaterThan",
                threshold = "80",
                severity = "Critical",
                message = "Spindle temperature high",
                raiseAndon = true,
                andonCategory = "Maintenance"
            }));
        await Ok(engineer.PostJsonAsync(
            $"{connectionUrl}/handshakes",
            new
            {
                code = "PART-CHECK",
                triggerTagId = triggerTag,
                triggerValue = "1",
                action = "ValidateRunningOperation",
                acknowledgeTagId = acknowledgeTag,
                successValue = "1",
                failureValue = "2"
            }));

        // Gateway key: shown once; a wrong key is refused.
        var key = (await Ok(engineer.PostAsync($"{Machines}/gateways/{gateway}/key", null))).GetProperty("key").GetString()!;
        var gatewayClient = factory.CreateClient();
        gatewayClient.DefaultRequestHeaders.Add(EdgeProtocol.KeyHeader, key);
        var intruder = factory.CreateClient();
        intruder.DefaultRequestHeaders.Add(EdgeProtocol.KeyHeader, $"{gateway:N}.wrong-secret");
        (await intruder.GetAsync("/" + EdgeProtocol.ConfigurationPath)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var configuration = await Ok(gatewayClient.GetAsync("/" + EdgeProtocol.ConfigurationPath));
        configuration.GetProperty("gatewayCode").GetString().ShouldBe("GW-MI1");
        var connectionDefinition = configuration.GetProperty("connections")[0];
        connectionDefinition.GetProperty("tags").GetArrayLength().ShouldBe(6);
        connectionDefinition
            .GetProperty("tags")
            .EnumerateArray()
            .Single(tag => tag.GetProperty("tagId").GetGuid() == triggerTag)
            .GetProperty("isUrgent")
            .GetBoolean()
            .ShouldBeTrue();
        var configurationVersion = configuration.GetProperty("configurationVersion").GetInt32();

        // A released order whose first operation runs on the machine.
        var order = await Ok(planner.PostJsonAsync(
            $"{Production}/orders",
            new { productId = product, plantId = plant, quantity = 10, release = true }));
        var orderId = order.GetProperty("id").GetGuid();
        var operation10 = order
            .GetProperty("operations")
            .EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10)
            .GetProperty("id")
            .GetGuid();
        await Ok(operatorClient.PostJsonAsync($"{Production}/operations/{operation10}/start", new { machineId = machine }));

        // First upload: machine running, counter baseline 100, temperature too high.
        var start = DateTimeOffset.UtcNow.AddSeconds(-30);
        var firstUpload = Upload(
            configurationVersion,
            connectionId,
            Sample(runningTag, "true", start),
            Sample(goodTag, "100", start),
            Sample(temperatureTag, "85.5", start),
            Sample(triggerTag, "0", start));
        var firstResponse = await Ok(gatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, firstUpload, MesApiFactory.Json));
        firstResponse.GetProperty("wasDuplicate").GetBoolean().ShouldBeFalse();

        // A retry of the same batch is recognised and changes nothing.
        var replay = await Ok(gatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, firstUpload, MesApiFactory.Json));
        replay.GetProperty("wasDuplicate").GetBoolean().ShouldBeTrue();

        var detail = await Ok(operatorClient.GetAsync($"{Machines}/{machine}"));
        detail.GetProperty("overview").GetProperty("state").GetString().ShouldBe("Running");
        detail.GetProperty("overview").GetProperty("runningOrderNumber").GetString().ShouldBe(order.GetProperty("number").GetString());
        detail.GetProperty("activeAlarms").GetArrayLength().ShouldBe(1);
        var alarm = detail.GetProperty("activeAlarms")[0];
        alarm.GetProperty("severity").GetString().ShouldBe("Critical");
        var alarmAndonCall = alarm.GetProperty("andonCallId").GetGuid();

        // The alarm raised a maintenance Andon call and notified the maintenance technician.
        var andonCall = await Ok(operatorClient.GetAsync($"{Andon}/calls/{alarmAndonCall}"));
        andonCall.GetProperty("source").GetString().ShouldBe("MachineAlarm");
        andonCall.GetProperty("category").GetString().ShouldBe("Maintenance");
        andonCall.GetProperty("escalationLevel").GetInt32().ShouldBe(1);
        var unread = await Ok(maintenance.GetAsync("/api/v1/notifications/unread-count"));
        unread.GetProperty("count").GetInt32().ShouldBeGreaterThan(0);

        // Second upload: 3 parts counted, temperature back to normal, part-ready trigger raised.
        var later = start.AddSeconds(20);
        var secondUpload = Upload(
            configurationVersion,
            connectionId,
            Sample(goodTag, "103", later),
            Sample(temperatureTag, "70", later),
            Sample(triggerTag, "1", later));
        var secondResponse = await Ok(gatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, secondUpload, MesApiFactory.Json));

        // The handshake is answered at once with a write of the success value to the acknowledge tag.
        var handshakeAnswer = secondResponse
            .GetProperty("writeCommands")
            .EnumerateArray()
            .Single(command => command.GetProperty("tagId").GetGuid() == acknowledgeTag);
        handshakeAnswer.GetProperty("value").GetString().ShouldBe("1");

        // The counted parts were confirmed on the running operation.
        var orderAfterCounting = await Ok(operatorClient.GetAsync($"{Production}/orders/{orderId}"));
        orderAfterCounting
            .GetProperty("operations")
            .EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10)
            .GetProperty("goodQuantity")
            .GetDecimal()
            .ShouldBe(3m);

        // The alarm cleared itself; the history of the temperature is kept.
        var activeAlarms = await Ok(operatorClient.GetAsync($"{Machines}/alarms?machineId={machine}&activeOnly=true"));
        activeAlarms.GetArrayLength().ShouldBe(0);
        var history = await Ok(operatorClient.GetAsync($"{Machines}/tags/{temperatureTag}/history"));
        history.GetArrayLength().ShouldBe(2);

        // Writing a value (supervisors, not operators): queued for the gateway, delivered with the next upload,
        // result reported back. Read-only tags cannot be written.
        (await operatorClient.PostJsonAsync($"{Machines}/tags/{speedTag}/write", new { value = "1", reason = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await supervisor.PostJsonAsync($"{Machines}/tags/{goodTag}/write", new { value = "0", reason = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var write = await Ok(supervisor.PostJsonAsync(
            $"{Machines}/tags/{speedTag}/write",
            new { value = "1200", reason = "Speed change for new batch" }));
        var writeId = write.GetProperty("id").GetGuid();
        var thirdResponse = await Ok(gatewayClient.PostAsJsonAsync(
            "/" + EdgeProtocol.UploadPath,
            Upload(configurationVersion, connectionId),
            MesApiFactory.Json));
        thirdResponse
            .GetProperty("writeCommands")
            .EnumerateArray()
            .ShouldContain(command => command.GetProperty("commandId").GetGuid() == writeId);
        var resultUpload = Upload(configurationVersion, connectionId) with
        {
            CommandResults = [new EdgeCommandResult(writeId, true, null, DateTimeOffset.UtcNow)],
        };
        await Ok(gatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, resultUpload, MesApiFactory.Json));
        var detailAfterWrite = await Ok(operatorClient.GetAsync($"{Machines}/{machine}"));
        detailAfterWrite
            .GetProperty("recentWrites")
            .EnumerateArray()
            .Single(command => command.GetProperty("id").GetGuid() == writeId)
            .GetProperty("status")
            .GetString()
            .ShouldBe("Succeeded");

        // Gateway health is visible in the configuration screens.
        var gatewayDetail = await Ok(engineer.GetAsync($"{Machines}/gateways/{gateway}"));
        gatewayDetail.GetProperty("isOnline").GetBoolean().ShouldBeTrue();

        // Replacing the key locks out the old one.
        await Ok(engineer.PostAsync($"{Machines}/gateways/{gateway}/key", null));
        (await gatewayClient.GetAsync("/" + EdgeProtocol.ConfigurationPath)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Andon_call_is_raised_acknowledged_and_resolved_with_permissions()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "andon.operator", "Operator");
        await TestUsers.CreateAsync(admin, "andon.leader", "TeamLeader");
        await TestUsers.CreateAsync(admin, "andon.auditor", "Auditor");
        var operatorClient = await factory.LoginAsync("andon.operator", TestUsers.Password);
        var teamLeader = await factory.LoginAsync("andon.leader", TestUsers.Password);
        var auditor = await factory.LoginAsync("andon.auditor", TestUsers.Password);

        var line = (await Ok(operatorClient.GetAsync($"{Andon}/lines"))).EnumerateArray().First();
        var lineId = line.GetProperty("id").GetGuid();

        (await auditor.PostJsonAsync($"{Andon}/calls", new { category = "Production", message = "x", productionLineId = lineId }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var call = await Ok(operatorClient.PostJsonAsync(
            $"{Andon}/calls",
            new { category = "Production", message = "Material shortage at station 10", productionLineId = lineId }));
        var callId = call.GetProperty("id").GetGuid();
        call.GetProperty("number").GetString()!.ShouldStartWith("AN-");
        call.GetProperty("status").GetString().ShouldBe("Open");
        call.GetProperty("escalationLevel").GetInt32().ShouldBe(1);

        // The team leader (first responder for production calls) is notified.
        var notifications = await Ok(teamLeader.GetAsync("/api/v1/notifications?unreadOnly=true"));
        notifications.EnumerateArray().ShouldContain(notification => notification.GetProperty("sourceId").GetGuid() == callId);

        var board = await Ok(operatorClient.GetAsync($"{Andon}/board/{lineId}"));
        board.GetProperty("openCalls").EnumerateArray().ShouldContain(openCall => openCall.GetProperty("id").GetGuid() == callId);

        (await operatorClient.PostAsync($"{Andon}/calls/{callId}/acknowledge", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Ok(teamLeader.PostAsync($"{Andon}/calls/{callId}/acknowledge", null)))
            .GetProperty("status").GetString().ShouldBe("Acknowledged");
        var resolved = await Ok(teamLeader.PostJsonAsync(
            $"{Andon}/calls/{callId}/resolve",
            new { resolution = "Material delivered from store" }));
        resolved.GetProperty("status").GetString().ShouldBe("Resolved");

        var markedRead = await Ok(teamLeader.PostAsync("/api/v1/notifications/read-all", null));
        markedRead.GetProperty("count").GetInt32().ShouldBeGreaterThan(0);
    }

    private static async Task<Guid> AddTagAsync(
        HttpClient client,
        string connectionUrl,
        string code,
        string address,
        string dataType,
        string access,
        string role,
        bool historized = false)
    {
        var connection = await Ok(client.PostJsonAsync(
            $"{connectionUrl}/tags",
            new { code, name = code, address, dataType, access, role, isHistorized = historized }));
        return connection
            .GetProperty("tags")
            .EnumerateArray()
            .Single(tag => tag.GetProperty("code").GetString() == code)
            .GetProperty("id")
            .GetGuid();
    }

    private static EdgeSample Sample(Guid tagId, string value, DateTimeOffset timestampUtc)
    {
        return new EdgeSample(tagId, value, TagQuality.Good, timestampUtc);
    }

    private static EdgeUpload Upload(int configurationVersion, Guid connectionId, params EdgeSample[] samples)
    {
        var connectionReport = new EdgeConnectionReport(connectionId, ConnectionState.Connected, null, 0, DateTimeOffset.UtcNow);
        return new EdgeUpload(
            Guid.NewGuid(),
            "test-agent",
            "test-host",
            configurationVersion,
            0,
            0,
            null,
            samples,
            [connectionReport],
            []);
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
