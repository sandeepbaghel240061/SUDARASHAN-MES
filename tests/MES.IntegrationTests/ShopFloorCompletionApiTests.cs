using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>SOP link, scale connection, scheduled report delivery and offline sync through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class ShopFloorCompletionApiTests(MesApiFactory factory)
{
    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    [Fact]
    public async Task A_routing_operation_links_to_an_approved_controlled_document()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "sop.engineer", "ManufacturingEngineer");
        await TestUsers.CreateAsync(admin, "sop.qa", "QualityManager");
        var engineer = await factory.LoginAsync("sop.engineer", TestUsers.Password);
        var quality = await factory.LoginAsync("sop.qa", TestUsers.Password);

        var each = await ProductionApiTests.Unit(admin, "EA");
        var finishedGood = await ProductionApiTests.Material(admin, "SOP-FG", "FinishedGood", each, isLotControlled: false);
        var product = (await Ok(admin.PostJsonAsync("/api/v1/master-data/products",
            new { code = "SOP-PROD", name = "SOP product", baseUomId = each, materialId = finishedGood, industry = "General" })))
            .GetProperty("id").GetGuid();
        var plant = await Org.FindAsync(admin, "PUN1");
        var routing = await Ok(admin.PostJsonAsync("/api/v1/engineering/routings",
            new { code = "SOP-RT", productId = product, type = "Standard", alternative = 1, name = "Main", plantId = plant }));
        var routingId = routing.GetProperty("id").GetGuid();
        var revisionId = routing.GetProperty("revisions")[0].GetProperty("id").GetGuid();
        var operationsUrl = $"/api/v1/engineering/routings/{routingId}/revisions/{revisionId}/operations";

        // the document does not exist yet
        (await admin.PostJsonAsync(operationsUrl, new { operationNumber = 10, name = "Clean", type = "Machining", documentCode = "SOP-CLEAN" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var created = await Ok(engineer.PostJsonAsync("/api/v1/documents",
            new { code = "SOP-CLEAN", title = "Cleaning", category = "StandardOperatingProcedure", contentReference = "//docs/clean.pdf", changeSummary = "First" }));
        var documentId = created.GetProperty("id").GetGuid();
        var revision = await Ok(admin.PostJsonAsync(operationsUrl, new { operationNumber = 10, name = "Clean", type = "Machining", documentCode = "sop-clean" }));
        revision.GetProperty("operations")[0].GetProperty("documentCode").GetString().ShouldBe("SOP-CLEAN");

        // no effective revision yet, then the approved one
        (await admin.GetAsync("/api/v1/documents/effective/SOP-CLEAN")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await Ok(engineer.PostJsonAsync($"/api/v1/documents/{documentId}/revisions/1/submit", new { }));
        await Ok(quality.PostJsonAsync($"/api/v1/documents/{documentId}/revisions/1/approve", new { }));
        var effective = await Ok(admin.GetAsync("/api/v1/documents/effective/SOP-CLEAN"));
        effective.GetProperty("revisionNumber").GetInt32().ShouldBe(1);
        effective.GetProperty("contentReference").GetString().ShouldBe("//docs/clean.pdf");
    }

    [Fact]
    public async Task A_network_scale_is_read_through_its_connection()
    {
        var admin = await factory.LoginAsync();
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var fakeScale = Task.Run(async () =>
        {
            using var connection = await listener.AcceptTcpClientAsync();
            var stream = connection.GetStream();
            var buffer = new byte[16];
            var read = await stream.ReadAsync(buffer);
            Encoding.ASCII.GetString(buffer, 0, read).ShouldStartWith("SI");
            await stream.WriteAsync(Encoding.ASCII.GetBytes("S S      6.50 kg\r\n"));
        });

        var scale = await Ok(admin.PostJsonAsync("/api/v1/dispensing/scales",
            new { code = "NET-SCALE", name = "Network scale", unitCode = "kg", capacity = 60, resolution = 0.01, calibrationIntervalDays = 30 }));
        var scaleId = scale.GetProperty("id").GetGuid();
        (await admin.GetAsync($"/api/v1/dispensing/scales/{scaleId}/reading")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PostJsonAsync($"/api/v1/dispensing/scales/{scaleId}/connection", new { connectionType = "Tcp", address = "127.0.0.1", port = 0 }))
            .StatusCode.ShouldBe((HttpStatusCode)422);
        await Ok(admin.PostJsonAsync($"/api/v1/dispensing/scales/{scaleId}/connection", new { connectionType = "Tcp", address = "127.0.0.1", port, protocol = "Sics" }));

        var reading = await Ok(admin.GetAsync($"/api/v1/dispensing/scales/{scaleId}/reading"));
        reading.GetProperty("weight").GetDecimal().ShouldBe(6.5m);
        reading.GetProperty("unitCode").GetString().ShouldBe("kg");
        reading.GetProperty("isStable").GetBoolean().ShouldBeTrue();
        await fakeScale;
        listener.Stop();
    }

    [Fact]
    public async Task A_saved_report_gets_a_schedule_that_needs_mail_to_run()
    {
        var admin = await factory.LoginAsync();
        var report = await Ok(admin.PostJsonAsync("/api/v1/reporting/saved", new
        {
            code = "SCHED-R1",
            name = "Orders",
            specification = new { datasetKey = "production-orders", maximumRows = 100 },
            isShared = true,
        }));
        var reportId = report.GetProperty("id").GetGuid();

        (await admin.PostJsonAsync("/api/v1/reporting/schedules", new { reportDefinitionId = reportId, frequency = "Weekly", hourUtc = 6, recipients = "not-an-address" }))
            .StatusCode.ShouldBe((HttpStatusCode)422);
        var schedule = await Ok(admin.PostJsonAsync("/api/v1/reporting/schedules",
            new { reportDefinitionId = reportId, frequency = "Daily", hourUtc = 6, recipients = "Boss@Example.com; boss@example.com, qa@example.com" }));
        schedule.GetProperty("recipients").GetString().ShouldBe("boss@example.com;qa@example.com");
        schedule.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        var scheduleId = schedule.GetProperty("id").GetGuid();

        // no mail server in the test: sending now is refused with a clear reason
        (await admin.PostJsonAsync($"/api/v1/reporting/schedules/{scheduleId}/run-now", new { })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var off = await Ok(admin.PostJsonAsync($"/api/v1/reporting/schedules/{scheduleId}/deactivate", new { }));
        off.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        var all = await Ok(admin.GetAsync("/api/v1/reporting/schedules"));
        all.EnumerateArray().Any(row => row.GetProperty("id").GetGuid() == scheduleId).ShouldBeTrue();
        (await admin.DeleteAsync($"/api/v1/reporting/schedules/{scheduleId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Offline_actions_are_replayed_once_and_a_rejected_one_does_not_stop_the_rest()
    {
        var admin = await factory.LoginAsync();
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var actions = new[]
        {
            new { clientActionId = firstId, kind = "Start", operationId = Guid.NewGuid(), occurredAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5) },
            new { clientActionId = secondId, kind = "Complete", operationId = Guid.NewGuid(), occurredAtUtc = DateTimeOffset.UtcNow.AddMinutes(-4) },
        };

        var first = await Ok(admin.PostJsonAsync("/api/v1/production/offline/sync", actions));
        first.GetArrayLength().ShouldBe(2);
        first[0].GetProperty("status").GetString().ShouldBe("Rejected");
        first[1].GetProperty("status").GetString().ShouldBe("Rejected");

        // the same actions again (the answer was lost on the way): nothing is processed twice
        var second = await Ok(admin.PostJsonAsync("/api/v1/production/offline/sync", actions));
        second[0].GetProperty("status").GetString().ShouldBe("Duplicate");
        second[1].GetProperty("status").GetString().ShouldBe("Duplicate");
    }
}
