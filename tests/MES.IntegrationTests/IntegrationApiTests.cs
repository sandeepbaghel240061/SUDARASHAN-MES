using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MES.IntegrationTests;

/// <summary>A tiny web server that plays the external system: it records what it receives and answers as told.</summary>
internal sealed class FakeExternalSystem : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly Task _loop;

    public FakeExternalSystem()
    {
        var port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(BaseUrl + "/");
        _listener.Start();
        _loop = Task.Run(RunAsync);
    }

    public string BaseUrl { get; }

    public ConcurrentQueue<ReceivedRequest> Received { get; } = new();

    /// <summary>Status codes to answer with, one per request; 200 when the queue is empty.</summary>
    public ConcurrentQueue<int> Answers { get; } = new();

    private static int FreePort()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private async Task RunAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception)
            {
                return;
            }
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            Received.Enqueue(new ReceivedRequest(
                context.Request.HttpMethod,
                context.Request.Url!.AbsolutePath,
                body,
                context.Request.Headers["Idempotency-Key"],
                context.Request.Headers["X-Mes-Signature"],
                context.Request.Headers["X-Api-Key"]));
            context.Response.StatusCode = Answers.TryDequeue(out var statusCode) ? statusCode : 200;
            context.Response.Close();
        }
    }

    public void Dispose()
    {
        _listener.Close();
        _loop.Wait(TimeSpan.FromSeconds(2));
    }

    internal sealed record ReceivedRequest(
        string Method,
        string Path,
        string Body,
        string? IdempotencyKey,
        string? Signature,
        string? ApiKey);
}

/// <summary>End-to-end checks of Phase 9 (ERP, PLM and external integration) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class IntegrationApiTests(MesApiFactory factory)
{
    private const string Integration = "/api/v1/integration";

    [Fact]
    public async Task Materials_arrive_from_the_erp_translated_idempotent_and_failures_wait_for_a_person()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "erp.service", "IntegrationService");
        await TestUsers.CreateAsync(admin, "erp.engineer", "IntegrationEngineer");
        await TestUsers.CreateAsync(admin, "erp.operator", "Operator");
        var service = await factory.LoginAsync("erp.service", TestUsers.Password);
        var engineer = await factory.LoginAsync("erp.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("erp.operator", TestUsers.Password);

        // Only integration engineers set up connections.
        (await operatorClient.PostJsonAsync($"{Integration}/connections", new { code = "ERP-A", name = "ERP" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var connection = await Ok(engineer.PostJsonAsync(
            $"{Integration}/connections",
            new { code = "ERP-A", name = "ERP A", systemType = "Erp", authMode = "None", timeoutSeconds = 10 }));
        var connectionId = connection.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync(
            $"{Integration}/flows",
            new
            {
                connectionId,
                name = "Materials from ERP",
                direction = "Inbound",
                entityType = "Material",
                httpMethod = "POST",
                fields = new object[]
                {
                    new { sourcePath = "matnr", targetField = "code", transform = "UpperCase", isRequired = true },
                    new { sourcePath = "maktx", targetField = "name", isRequired = true },
                    new { sourcePath = "mtart", targetField = "type", transform = "Lookup", isRequired = true, lookupTable = "ROH=RawMaterial;FERT=FinishedGood" },
                    new { sourcePath = "meins", targetField = "baseUom", transform = "Lookup", isRequired = true, lookupTable = "ST=EA;KG=KGM" },
                    new { sourcePath = "chargable", targetField = "lotControlled", transform = "Boolean" },
                },
            }));

        // The engineer can try the mapping on a sample before anything is switched on.
        var preview = await Ok(engineer.PostJsonAsync(
            $"{Integration}/flows/preview",
            new
            {
                fields = new[] { new { sourcePath = "a", targetField = "b", transform = "Number" } },
                sample = """{ "a": "3,5" }""",
            }));
        preview.GetProperty("isValid").GetBoolean().ShouldBeTrue();

        // The engineer cannot send data in; the service account can.
        var document = """{ "matnr": "erp-bolt-1", "maktx": "Hex bolt M8", "mtart": "ROH", "meins": "ST", "chargable": "X" }""";
        (await Post(engineer, "ERP-A", "Material", document, "msg-1")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var created = await Ok(Post(service, "ERP-A", "Material", document, "msg-1"));
        created.GetProperty("status").GetString().ShouldBe("Succeeded");
        created.GetProperty("resultReference").GetString().ShouldBe("ERP-BOLT-1");

        var found = await Ok(admin.GetAsync("/api/v1/master-data/materials?search=ERP-BOLT-1"));
        var material = found.GetProperty("items").EnumerateArray().Single();
        material.GetProperty("name").GetString().ShouldBe("Hex bolt M8");
        material.GetProperty("type").GetString().ShouldBe("RawMaterial");
        material.GetProperty("baseUomCode").GetString().ShouldBe("EA");
        material.GetProperty("isLotControlled").GetBoolean().ShouldBeTrue();

        // The same message id again changes nothing; a new message with new data updates the material.
        var duplicate = await Ok(Post(service, "ERP-A", "Material", document.Replace("Hex bolt M8", "CHANGED"), "msg-1"));
        duplicate.GetProperty("isDuplicate").GetBoolean().ShouldBeTrue();
        var updated = await Ok(Post(
            service,
            "ERP-A",
            "Material",
            document.Replace("Hex bolt M8", "Hex bolt M8 zinc"),
            "msg-2"));
        updated.GetProperty("status").GetString().ShouldBe("Succeeded");
        (await Ok(admin.GetAsync("/api/v1/master-data/materials?search=ERP-BOLT-1")))
            .GetProperty("items").EnumerateArray().Single().GetProperty("name").GetString().ShouldBe("Hex bolt M8 zinc");

        // An unknown unit is refused (422), kept as a failed message, and a person can discard it.
        var bad = await Post(service, "ERP-A", "Material", document.Replace("\"ST\"", "\"QQ\"").Replace("erp-bolt-1", "erp-bolt-2"), "msg-3");
        bad.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var failed = (await Ok(engineer.GetAsync($"{Integration}/messages?status=Failed&businessKey=ERP-BOLT-2")))
            .GetProperty("items").EnumerateArray().Single();
        failed.GetProperty("errorMessage").GetString()!.ShouldContain("QQ");
        var failedId = failed.GetProperty("id").GetGuid();
        (await operatorClient.PostJsonAsync($"{Integration}/messages/{failedId}/discard", new { reason = "x" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var discarded = await Ok(engineer.PostJsonAsync($"{Integration}/messages/{failedId}/discard", new { reason = "Wrong unit in the ERP" }));
        discarded.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Discarded");

        // A mapping error (missing required field) is also a refusal, not a server error.
        (await Post(service, "ERP-A", "Material", """{ "maktx": "No number" }""", "msg-4"))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var summary = await Ok(engineer.GetAsync($"{Integration}/summary"));
        summary.GetProperty("activeConnections").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task Orders_flow_from_the_erp_and_status_and_confirmations_flow_back_with_retries()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "erp2.service", "IntegrationService");
        await TestUsers.CreateAsync(admin, "erp2.engineer", "IntegrationEngineer");
        await TestUsers.CreateAsync(admin, "erp2.planner", "ProductionPlanner");
        await TestUsers.CreateAsync(admin, "erp2.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "erp2.operator", "Operator");
        var service = await factory.LoginAsync("erp2.service", TestUsers.Password);
        var engineer = await factory.LoginAsync("erp2.engineer", TestUsers.Password);
        var planner = await factory.LoginAsync("erp2.planner", TestUsers.Password);
        var qa = await factory.LoginAsync("erp2.qa", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("erp2.operator", TestUsers.Password);
        await ProductionApiTests.SetUpProductAsync(admin, qa, "IG");

        using var erp = new FakeExternalSystem();
        var connectionId = (await Ok(engineer.PostJsonAsync(
            $"{Integration}/connections",
            new
            {
                code = "ERP-B",
                name = "ERP B",
                systemType = "Erp",
                baseUrl = erp.BaseUrl,
                authMode = "ApiKeyHeader",
                authHeaderName = "X-Api-Key",
                secretName = "TEST_KEY",
                timeoutSeconds = 10,
            }))).GetProperty("id").GetGuid();
        var connectionState = await Ok(engineer.GetAsync($"{Integration}/connections/{connectionId}"));
        connectionState.GetProperty("secretConfigured").GetBoolean().ShouldBeTrue();
        connectionState.ToString().ShouldNotContain("integration-test-secret");
        var test = await Ok(engineer.PostJsonAsync($"{Integration}/connections/{connectionId}/test", new { }));
        test.GetProperty("succeeded").GetBoolean().ShouldBeTrue();
        erp.Received.TryDequeue(out var testCall).ShouldBeTrue();
        testCall!.ApiKey.ShouldBe("integration-test-secret");

        // Inbound flow for orders (ERP names), outbound flows for status and confirmations.
        await Ok(engineer.PostJsonAsync(
            $"{Integration}/flows",
            new
            {
                connectionId,
                name = "Orders from ERP",
                direction = "Inbound",
                entityType = "ProductionOrder",
                httpMethod = "POST",
                fields = new object[]
                {
                    new { sourcePath = "aufnr", targetField = "externalReference", isRequired = true },
                    new { sourcePath = "matnr", targetField = "productCode", transform = "UpperCase", isRequired = true },
                    new { sourcePath = "werks", targetField = "plantCode", isRequired = true },
                    new { sourcePath = "gamng", targetField = "quantity", transform = "Number", isRequired = true },
                    new { sourcePath = "prio", targetField = "priority", transform = "Number" },
                    new { sourcePath = "aktion", targetField = "action" },
                    new { sourcePath = "grund", targetField = "reason" },
                },
            }));
        var statusFlow = await Ok(engineer.PostJsonAsync(
            $"{Integration}/flows",
            new
            {
                connectionId,
                name = "Order status to ERP",
                direction = "Outbound",
                entityType = "ProductionOrderStatus",
                relativeUrl = "/api/orders/status",
                httpMethod = "POST",
                fields = new object[]
                {
                    new { sourcePath = "externalReference", targetField = "header.aufnr", isRequired = true },
                    new { sourcePath = "status", targetField = "header.status", transform = "Lookup", lookupTable = "Released=REL;Created=CRTD" },
                    new { sourcePath = "goodQuantity", targetField = "yield" },
                },
            }));
        await Ok(engineer.PostJsonAsync(
            $"{Integration}/flows",
            new
            {
                connectionId,
                name = "Confirmations to ERP",
                direction = "Outbound",
                entityType = "ProductionConfirmation",
                relativeUrl = "/api/confirmations",
                httpMethod = "POST",
                fields = Array.Empty<object>(),
            }));
        (await engineer.PostJsonAsync($"{Integration}/flows", new
        {
            connectionId,
            name = "Again",
            direction = "Outbound",
            entityType = "ProductionOrderStatus",
            relativeUrl = "/x",
            httpMethod = "POST",
            fields = Array.Empty<object>(),
        })).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // The ERP creates an order. A second delivery with another message id and the same ERP order does not create a second order.
        var orderDocument = """{ "aufnr": "4711", "matnr": "ig-prod", "werks": "PUN1", "gamng": "25", "prio": 2 }""";
        var received = await Ok(Post(service, "ERP-B", "ProductionOrder", orderDocument, "order-1"));
        received.GetProperty("status").GetString().ShouldBe("Succeeded");
        var orderNumber = received.GetProperty("resultReference").GetString()!;
        orderNumber.ShouldStartWith("PO-");
        var again = await Ok(Post(service, "ERP-B", "ProductionOrder", orderDocument.Replace("\"prio\": 2", "\"prio\": 1"), "order-2"));
        again.GetProperty("resultReference").GetString().ShouldBe(orderNumber);
        var orders = await Ok(planner.GetAsync("/api/v1/production/orders?search=4711"));
        var order = orders.GetProperty("items").EnumerateArray().Single();
        order.GetProperty("number").GetString().ShouldBe(orderNumber);
        order.GetProperty("priority").GetInt32().ShouldBe(1);
        var orderId = order.GetProperty("id").GetGuid();

        // The creation of the order, the change of its priority by the ERP and the release were queued for the ERP.
        // Delivery goes in the order they happened.
        await Ok(planner.PostJsonAsync($"/api/v1/production/orders/{orderId}/release", new { }));
        var deliveredFirst = await Ok(engineer.PostJsonAsync($"{Integration}/messages/deliver-now", new { }));
        deliveredFirst.GetProperty("delivered").GetInt32().ShouldBe(3);
        var calls = erp.Received.ToList();
        calls.Count.ShouldBe(3);
        calls.ShouldAllBe(call => call.Path == "/api/orders/status" && call.ApiKey == "integration-test-secret");
        var first = JsonDocument.Parse(calls[0].Body).RootElement;
        first.GetProperty("header").GetProperty("aufnr").GetString().ShouldBe("4711");
        first.GetProperty("header").GetProperty("status").GetString().ShouldBe("CRTD");
        JsonDocument.Parse(calls[1].Body).RootElement.GetProperty("header").GetProperty("status").GetString().ShouldBe("CRTD");
        JsonDocument.Parse(calls[2].Body).RootElement.GetProperty("header").GetProperty("status").GetString().ShouldBe("REL");
        // The body is signed with the secret of the connection and carries an idempotency key.
        var expectedSignature = Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes("integration-test-secret"),
            Encoding.UTF8.GetBytes(calls[0].Body))).ToLowerInvariant();
        calls[0].Signature.ShouldBe("sha256=" + expectedSignature);
        Guid.TryParse(calls[0].IdempotencyKey, out _).ShouldBeTrue();
        _ = statusFlow;

        // Hold the order: the other system is down (500), then refuses (400, permanent), then accepts after a person retries.
        while (erp.Received.TryDequeue(out _)) { }
        erp.Answers.Enqueue(500);
        erp.Answers.Enqueue(400);
        await Ok(admin.PostJsonAsync($"/api/v1/production/orders/{orderId}/hold", new { reason = "Material shortage" }));
        await Ok(engineer.PostJsonAsync($"{Integration}/messages/deliver-now", new { }));
        var failed = (await Ok(engineer.GetAsync($"{Integration}/messages?status=Failed&businessKey={orderNumber}")))
            .GetProperty("items").EnumerateArray().Single();
        failed.GetProperty("attemptCount").GetInt32().ShouldBe(1);
        failed.GetProperty("responseStatusCode").GetInt32().ShouldBe(500);
        failed.GetProperty("nextAttemptAtUtc").ValueKind.ShouldBe(JsonValueKind.String);
        var messageId = failed.GetProperty("id").GetGuid();

        await Ok(engineer.PostJsonAsync($"{Integration}/messages/{messageId}/retry", new { }));
        await Ok(engineer.PostJsonAsync($"{Integration}/messages/deliver-now", new { }));
        var dead = (await Ok(engineer.GetAsync($"{Integration}/messages?status=DeadLetter&businessKey={orderNumber}")))
            .GetProperty("items").EnumerateArray().Single();
        dead.GetProperty("responseStatusCode").GetInt32().ShouldBe(400);

        await Ok(engineer.PostJsonAsync($"{Integration}/messages/{messageId}/retry", new { }));
        await Ok(engineer.PostJsonAsync($"{Integration}/messages/deliver-now", new { }));
        var done = await Ok(engineer.GetAsync($"{Integration}/messages/{messageId}"));
        done.GetProperty("summary").GetProperty("status").GetString().ShouldBe("Succeeded");
        JsonDocument.Parse(erp.Received.Last().Body).RootElement.GetProperty("header").GetProperty("status").GetString()
            .ShouldBe("OnHold");

        // Switching the outbound flow off stops new messages for that kind of data.
        var statusFlowId = statusFlow.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync($"{Integration}/flows/{statusFlowId}/active", new { active = false }));
        var before = (await Ok(engineer.GetAsync($"{Integration}/messages?businessKey={orderNumber}")))
            .GetProperty("totalCount").GetInt32();
        await Ok(admin.PostJsonAsync($"/api/v1/production/orders/{orderId}/resume", new { }));
        (await Ok(engineer.GetAsync($"{Integration}/messages?businessKey={orderNumber}")))
            .GetProperty("totalCount").GetInt32().ShouldBe(before);

        // The order came from the ERP: its dates and quantity are the ERP's, the shop floor can still set the priority.
        var erpOrder = await Ok(planner.GetAsync($"/api/v1/production/orders/{orderId}"));
        erpOrder.GetProperty("source").GetString().ShouldBe("Erp");
        (await planner.PostJsonAsync(
            $"/api/v1/production/orders/{orderId}/reschedule",
            new { plannedStart = DateTimeOffset.UtcNow.AddDays(1), dueDate = DateTimeOffset.UtcNow.AddDays(3) }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await planner.PostJsonAsync($"/api/v1/production/orders/{orderId}/split", new { quantity = 5 }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await planner.PostJsonAsync($"/api/v1/production/orders/{orderId}/priority", new { priority = 3 }))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await planner.PostJsonAsync(
            "/api/v1/production/orders",
            new { productId = erpOrder.GetProperty("productId").GetGuid(), plantId = erpOrder.GetProperty("plantId").GetGuid(), quantity = 1, source = "Erp" }))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Ok(planner.GetAsync("/api/v1/production/orders?source=Erp&search=4711"))).GetProperty("totalCount").GetInt32().ShouldBe(1);
        (await Ok(planner.GetAsync("/api/v1/production/orders?source=Mes&search=4711"))).GetProperty("totalCount").GetInt32().ShouldBe(0);

        // The ERP service account may cancel an order (planning right) but not hold or resume it (supervisor right).
        (await Post(
            service,
            "ERP-B",
            "ProductionOrder",
            orderDocument.Replace("\"prio\": 2", "\"prio\": 1, \"aktion\": \"Hold\", \"grund\": \"ERP credit block\""),
            "order-3")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Ok(admin.GetAsync($"/api/v1/production/orders/{orderId}"))).GetProperty("status").GetString().ShouldBe("Released");
        (await Post(
            service,
            "ERP-B",
            "ProductionOrder",
            orderDocument.Replace("\"prio\": 2", "\"prio\": 1, \"aktion\": \"Explode\""),
            "order-4")).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        await Ok(Post(
            service,
            "ERP-B",
            "ProductionOrder",
            orderDocument.Replace("\"prio\": 2", "\"prio\": 1, \"aktion\": \"Cancel\", \"grund\": \"ERP order deleted\""),
            "order-5"));
        (await Ok(admin.GetAsync($"/api/v1/production/orders/{orderId}"))).GetProperty("status").GetString().ShouldBe("Cancelled");
        _ = operatorClient;
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string connectionCode, string entityType, string document, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{Integration}/inbound/{connectionCode}/{entityType}")
        {
            Content = new StringContent(document, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }
}
