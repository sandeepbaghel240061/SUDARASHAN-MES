using System.Net;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of Phase 7b (maintenance, calibration, tools and workforce) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class MaintenanceApiTests(MesApiFactory factory)
{
    private const string Maintenance = "/api/v1/maintenance";
    private const string Workforce = "/api/v1/workforce";
    private const string Production = "/api/v1/production";

    [Fact]
    public async Task Planned_and_breakdown_work_orders_run_through_their_life_cycle_and_feed_reliability()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "mnt.manager", "MaintenanceManager");
        await TestUsers.CreateAsync(admin, "mnt.tech", "MaintenanceTechnician");
        await TestUsers.CreateAsync(admin, "mnt.operator", "Operator");
        var manager = await factory.LoginAsync("mnt.manager", TestUsers.Password);
        var technician = await factory.LoginAsync("mnt.tech", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("mnt.operator", TestUsers.Password);

        var plant = await Org.FindAsync(admin, "PUN1");
        var press = (await Ok(admin.PostJsonAsync(
            "/api/v1/engineering/equipment",
            new { code = "MNT-PRESS", name = "Hydraulic press", @class = "Machine", plantId = plant })))
            .GetProperty("id").GetGuid();

        // Technicians cannot plan; the manager creates a monthly plan with a measured checklist step.
        (await technician.PostJsonAsync($"{Maintenance}/plans", new { code = "MNT-PM-X" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var plan = await Ok(manager.PostJsonAsync(
            $"{Maintenance}/plans",
            new
            {
                code = "MNT-PM-PRESS",
                equipmentId = press,
                name = "Monthly press service",
                type = "Preventive",
                trigger = "Calendar",
                intervalDays = 30,
                leadDays = 3,
                priority = "Normal",
                estimatedMinutes = 90,
                tasks = new[]
                {
                    new { description = "Check oil pressure", requiresMeasurement = true, unit = "bar", lowerLimit = 180, upperLimit = 220 },
                },
            }));
        var planId = plan.GetProperty("plan").GetProperty("id").GetGuid();
        plan.GetProperty("plan").GetProperty("isDue").GetBoolean().ShouldBeFalse();

        // Work order from the plan: the technician starts, records the checklist and completes; the manager closes.
        var created = await Ok(manager.PostJsonAsync($"{Maintenance}/plans/{planId}/work-orders", new { }));
        var workOrderId = created.GetProperty("id").GetGuid();
        (await manager.PostJsonAsync($"{Maintenance}/plans/{planId}/work-orders", new { })).StatusCode
            .ShouldBe(HttpStatusCode.Conflict);
        await Ok(manager.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/assign", new { technician = "mnt.tech" }));
        var started = await Ok(technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/start", new { }));
        started.GetProperty("workOrder").GetProperty("status").GetString().ShouldBe("InProgress");
        var taskId = started.GetProperty("tasks")[0].GetProperty("id").GetGuid();
        (await technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/complete", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/tasks/{taskId}/record", new { measuredValue = 200 }));
        await Ok(technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/labor", new { minutes = 75 }));
        var completed = await Ok(technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/complete", new { notes = "All good" }));
        completed.GetProperty("workOrder").GetProperty("status").GetString().ShouldBe("Completed");
        completed.GetProperty("laborMinutes").GetInt32().ShouldBe(75);
        (await technician.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/close", new { })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        var closed = await Ok(manager.PostJsonAsync($"{Maintenance}/work-orders/{workOrderId}/close", new { }));
        closed.GetProperty("workOrder").GetProperty("status").GetString().ShouldBe("Closed");
        var planAfterWork = await Ok(manager.GetAsync($"{Maintenance}/plans/{planId}"));
        planAfterWork.GetProperty("plan").GetProperty("lastPerformedOn").GetString().ShouldNotBeNull();

        // An operator reports a breakdown: the press goes down until the repair is completed.
        var breakdown = await Ok(operatorClient.PostJsonAsync(
            $"{Maintenance}/work-orders",
            new
            {
                type = "Breakdown",
                priority = "Emergency",
                title = "Press does not build pressure",
                equipmentId = press,
                failureStartedAtUtc = DateTimeOffset.UtcNow.AddHours(-2),
            }));
        var breakdownId = breakdown.GetProperty("workOrder").GetProperty("id").GetGuid();
        (await EquipmentStatusAsync(manager, press)).ShouldBe("Down");
        (await operatorClient.PostJsonAsync(
            $"{Maintenance}/work-orders",
            new { type = "Preventive", priority = "Normal", title = "x", equipmentId = press })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);

        await Ok(technician.PostJsonAsync($"{Maintenance}/work-orders/{breakdownId}/start", new { }));
        (await technician.PostJsonAsync($"{Maintenance}/work-orders/{breakdownId}/complete", new { failureCode = "HYD" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(technician.PostJsonAsync(
            $"{Maintenance}/work-orders/{breakdownId}/complete",
            new { failureCode = "HYD", cause = "Seal leaking", remedy = "Seal replaced" }));
        (await EquipmentStatusAsync(manager, press)).ShouldBe("Available");

        var reliability = await Ok(manager.GetAsync($"{Maintenance}/reliability"));
        var pressRow = reliability.GetProperty("rows").EnumerateArray()
            .Single(row => row.GetProperty("equipmentId").GetGuid() == press);
        pressRow.GetProperty("failureCount").GetInt32().ShouldBe(1);
        pressRow.GetProperty("meanTimeToRepairHours").GetDecimal().ShouldBeGreaterThan(1.9m);

        var history = await Ok(manager.GetAsync($"{Maintenance}/equipment/{press}/history"));
        history.GetProperty("workOrders").GetArrayLength().ShouldBe(2);
        var dashboard = await Ok(manager.GetAsync($"{Maintenance}/dashboard"));
        dashboard.GetProperty("openBreakdowns").GetInt32().ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task Failed_calibration_blocks_a_torque_tool_until_it_passes()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "cal.manager", "MaintenanceManager");
        var manager = await factory.LoginAsync("cal.manager", TestUsers.Password);

        var tool = (await Ok(admin.PostJsonAsync(
            "/api/v1/master-data/tools",
            new { code = "CAL-WRENCH", name = "Torque wrench 10-50", toolType = "Torque wrench", serialNumber = "TW-0042" })))
            .GetProperty("id").GetGuid();
        var configured = await Ok(manager.PutJsonAsync(
            $"{Maintenance}/tools/{tool}/management",
            new
            {
                lifeLimit = 10000,
                lifeWarningPercent = 90,
                isTorqueTool = true,
                torqueMinimumNewtonMetres = 10,
                torqueMaximumNewtonMetres = 50,
                calibrationIntervalDays = 180,
            }));
        configured.GetProperty("usageProblems").GetArrayLength().ShouldBe(1);

        var neverCalibrated = await Ok(manager.GetAsync($"{Maintenance}/tools/validate?code=TW-0042"));
        neverCalibrated.GetProperty("canBeUsed").GetBoolean().ShouldBeFalse();
        var due = await Ok(manager.GetAsync($"{Maintenance}/calibrations/due"));
        due.EnumerateArray().Any(row => row.GetProperty("target").GetProperty("toolId").GetString() == tool.ToString()).ShouldBeTrue();

        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var failed = await Ok(manager.PostJsonAsync(
            $"{Maintenance}/calibrations",
            new
            {
                toolId = tool,
                calibratedOn = today,
                points = new[] { new { description = "30 N·m", nominalValue = 30, tolerance = 1.2, asFoundValue = 33.0 } },
            }));
        failed.GetProperty("calibration").GetProperty("result").GetString().ShouldBe("Fail");
        var blocked = await Ok(manager.GetAsync($"{Maintenance}/tools/validate?code=CAL-WRENCH"));
        blocked.GetProperty("canBeUsed").GetBoolean().ShouldBeFalse();
        var calibrationId = failed.GetProperty("calibration").GetProperty("id").GetGuid();
        var impact = await Ok(manager.GetAsync($"{Maintenance}/calibrations/{calibrationId}/impact"));
        impact.GetProperty("wasFoundOutOfTolerance").GetBoolean().ShouldBeTrue();

        var adjusted = await Ok(manager.PostJsonAsync(
            $"{Maintenance}/calibrations",
            new
            {
                toolId = tool,
                calibratedOn = today,
                certificateNumber = "LAB-7781",
                points = new[] { new { description = "30 N·m", nominalValue = 30, tolerance = 1.2, asFoundValue = 33.0, asLeftValue = 30.2 } },
            }));
        adjusted.GetProperty("calibration").GetProperty("result").GetString().ShouldBe("PassAfterAdjustment");
        var usable = await Ok(manager.GetAsync($"{Maintenance}/tools/validate?code=CAL-WRENCH"));
        usable.GetProperty("canBeUsed").GetBoolean().ShouldBeTrue();
        usable.GetProperty("torqueMaximumNewtonMetres").GetDecimal().ShouldBe(50);
    }

    [Fact]
    public async Task Operations_that_need_a_skill_only_start_with_a_qualified_operator()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "wf.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "wf.trainer", "TrainingCoordinator");
        await TestUsers.CreateAsync(admin, "wf.approver", "QualityManager");
        var planner = await factory.LoginAsync("wf.planner", TestUsers.Password);
        var trainer = await factory.LoginAsync("wf.trainer", TestUsers.Password);
        var approver = await factory.LoginAsync("wf.approver", TestUsers.Password);

        var skill = await Ok(trainer.PostJsonAsync(
            $"{Workforce}/skills",
            new { code = "WF-CUT", name = "Saw cutting", category = "Machining", requiresCertificate = false, validityMonths = 12 }));
        var skillId = skill.GetProperty("id").GetGuid();
        var (product, _, plant, _) = await ProductionApiTests.SetUpProductAsync(
            admin,
            approver,
            "WFQ",
            skillCodeOnFirstOperation: "WF-CUT");
        var operatorRecord = (await Ok(admin.PostJsonAsync(
            "/api/v1/master-data/operators",
            new { employeeNumber = "WF-0001", firstName = "Asha", lastName = "Patil", plantId = plant })))
            .GetProperty("id").GetGuid();

        var order = await Ok(planner.PostJsonAsync(
            $"{Production}/orders",
            new { productId = product, plantId = plant, quantity = 5, release = true }));
        var operation10 = order
            .GetProperty("operations")
            .EnumerateArray()
            .Single(operation => operation.GetProperty("operationNumber").GetInt32() == 10)
            .GetProperty("id")
            .GetGuid();

        // Without an operator, or with an unqualified one, the start is refused.
        (await admin.PostJsonAsync($"{Production}/operations/{operation10}/start", new { })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var refused = await admin.PostJsonAsync($"{Production}/operations/{operation10}/start", new { operatorId = operatorRecord });
        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await refused.Content.ReadAsStringAsync()).ShouldContain("not qualified");

        // A trainee is still not allowed; a qualified operator is.
        await Ok(trainer.PostJsonAsync(
            $"{Workforce}/qualifications",
            new { operatorId = operatorRecord, skillId, level = "Trainee" }));
        var check = await Ok(trainer.GetAsync($"{Workforce}/check?operatorId={operatorRecord}&skillCode=WF-CUT"));
        check.GetProperty("isQualified").GetBoolean().ShouldBeFalse();
        (await admin.PostJsonAsync($"{Production}/operations/{operation10}/start", new { operatorId = operatorRecord })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        (await planner.PostJsonAsync(
            $"{Workforce}/qualifications",
            new { operatorId = operatorRecord, skillId, level = "Qualified" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var granted = await Ok(trainer.PostJsonAsync(
            $"{Workforce}/qualifications",
            new { operatorId = operatorRecord, skillId, level = "Qualified", trainingReference = "TR-2026-14" }));
        granted.GetProperty("level").GetString().ShouldBe("Qualified");
        granted.GetProperty("validUntil").GetString().ShouldNotBeNull();
        await Ok(admin.PostJsonAsync($"{Production}/operations/{operation10}/start", new { operatorId = operatorRecord }));

        var matrix = await Ok(trainer.GetAsync($"{Workforce}/skill-matrix"));
        var row = matrix.GetProperty("rows").EnumerateArray()
            .Single(matrixRow => matrixRow.GetProperty("operatorId").GetGuid() == operatorRecord);
        row.GetProperty("cells").EnumerateArray()
            .Single(cell => cell.GetProperty("skillId").GetGuid() == skillId)
            .GetProperty("isValid").GetBoolean().ShouldBeTrue();
    }

    private static async Task<string?> EquipmentStatusAsync(HttpClient client, Guid equipmentId)
    {
        var history = await Ok(client.GetAsync($"{Maintenance}/equipment/{equipmentId}/history"));
        return history.GetProperty("equipment").GetProperty("status").GetString();
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new ShouldAssertException($"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {body}");
        }
        return await response.JsonAsync();
    }
}
