using System.Net.Http.Json;
using System.Text.Json;
using MES.Application.Abstractions;
using MES.Domain.Machines;
using MES.MachineIntegration.Drivers;
using MES.MachineIntegration.Edge;
using MES.MachineIntegration.Integrator;
using MES.OpcSimulator;
using MES.OpcSimulator.Provisioning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace MES.IntegrationTests;

/// <summary>
/// The Machine Integrator against a real OPC UA server: the simulator runs inside the test, the demo configuration is
/// created through the REST API (the same code as "MES.OpcSimulator provision"), and the test plays the edge gateway
/// with the real OPC UA driver. It proves that values flow from the OPC server into the MES, that triggers run
/// actions, and that tag writes made by actions arrive on the OPC server (and are visible when read back over OPC UA).
/// </summary>
[Collection(nameof(ApiCollection))]
public class OpcSimulationApiTests(MesApiFactory factory)
{
    private const string Integrator = "/api/v1/integrator";

    [Fact]
    public async Task Machine_Integrator_actions_write_tags_to_the_simulated_OPC_server_and_react_to_its_values()
    {
        var port = 48400 + Random.Shared.Next(1, 500);
        var simulatorOptions = new SimulatedOpcServerOptions
        {
            // Listens on all addresses, as in a container; the client connects through "localhost".
            EndpointUrl = $"opc.tcp://0.0.0.0:{port}/SudarashanSimulator",
            PkiPath = Path.Combine(Path.GetTempPath(), "mes-it-opc-server-" + Guid.NewGuid().ToString("N")[..8]),
            // The test moves the machine on by itself, so the simulation clock must not tick.
            TickMilliseconds = 3_600_000,
            StartRunning = false,
        };
        await using var simulator = new SimulatedOpcServerHost(simulatorOptions);
        await simulator.StartAsync();

        // ---- set up: demo configuration through the REST API -----------------------------------------
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "opcsim.releaser", "ProcessEngineer");
        var releaser = await factory.LoginAsync("opcsim.releaser", TestUsers.Password);

        var settings = new OpcDemoSettings { OpcEndpoint = simulator.ClientEndpointUrl };
        var provisioner = new OpcDemoProvisioner(new MesApiClient(admin), settings);
        var demo = await provisioner.ProvisionAsync(false, new MesApiClient(releaser), CancellationToken.None);
        demo.ProcessReleased.ShouldBeTrue();
        demo.GatewayKey.ShouldNotBeNullOrWhiteSpace();
        demo.TagIdsByCode.Count.ShouldBe(SimulatedTagCatalog.All.Count);
        demo.ActionGroupIdsByCode.Count.ShouldBeGreaterThanOrEqualTo(10);

        // Running the setup again changes nothing.
        var secondRun = await new OpcDemoProvisioner(new MesApiClient(admin), settings)
            .ProvisionAsync(false, null, CancellationToken.None);
        secondRun.GatewayKey.ShouldBeNull();
        secondRun.ActionGroupIdsByCode.Count.ShouldBe(demo.ActionGroupIdsByCode.Count);
        secondRun.Messages.ShouldContain(message => message.StartsWith("0 action groups created"));

        // The gateway is played by this test with the real OPC UA driver.
        await using var gateway = await SimulatedGateway.StartAsync(factory, demo);

        // ---- 1. start-up trigger + Write points action: a tag is written on the OPC server -------------
        await gateway.PumpAsync();
        simulator.Simulation.GetString("Commands.OperatorMessage").ShouldBe(string.Empty);
        await RunProcessorUntilQuietAsync(firstRound: true);
        await gateway.PumpAsync();
        simulator.Simulation.GetString("Commands.OperatorMessage").ShouldBe("MES connected");
        (await gateway.ReadFromOpcServerAsync("OperatorMessage")).ShouldBe("MES connected");

        // ---- 2. manual group: command handshake (write true, the machine acknowledges and resets) ------
        simulator.Simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateStopped);
        await RunManualGroupAsync(admin, demo, "SIM-CMD-START");
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        (await gateway.ReadFromOpcServerAsync("State")).ShouldBe("1");
        (await gateway.ReadFromOpcServerAsync("CommandAck")).ShouldBe("1");
        (await gateway.ReadFromOpcServerAsync("StartCommand")).ShouldBe("false");

        // A point change without a formula: the state change is logged with the previous state.
        await gateway.PumpAsync();
        await RunProcessorUntilQuietAsync();
        (await File.ReadAllTextAsync(LogFile("sim-states.log"))).ShouldContain("state 0 -> 1");

        // ---- 3. interval triggers (plain and with a formula) ---------------------------------------
        // The machine is running and still cold, so the warm-up formula holds. Both groups wait one full interval.
        await Task.Delay(TimeSpan.FromSeconds(11));
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        (await gateway.ReadFromOpcServerAsync("MesHeartbeat")).ShouldBe("1");
        (await gateway.ReadFromOpcServerAsync("AndonLamp")).ShouldBe("2");
        (await File.ReadAllTextAsync(LogFile("sim-warmup.log"))).ShouldContain("warming up");
        (await File.ReadAllTextAsync(LogFile("sim-heartbeat.log"))).ShouldContain("heartbeat=");

        // ---- 4. point change with a formula + Invoke process action ----------------------------------
        // Ten good parts: the machine produces them, the gateway uploads the counter, the formula (multiple of 10) holds.
        while (simulator.Simulation.GetUInt32("Counters.GoodCount") < 10)
        {
            simulator.Simulation.Advance(TimeSpan.FromSeconds(2));
        }
        var goodCountBeforeUpload = simulator.Simulation.GetUInt32("Counters.GoodCount");
        goodCountBeforeUpload.ShouldBe(10u);
        await gateway.PumpAsync();
        await RunProcessorUntilQuietAsync();
        (await File.ReadAllTextAsync(LogFile("sim-milestones.log"))).ShouldContain("milestone: 10 good parts");
        var milestoneRuns = await ExecutionsAsync(admin, demo.ActionGroupIdsByCode["SIM-PART-MILESTONE"]);
        var processRun = milestoneRuns.Single(run => run.GetProperty("actionCode").GetString() == "PROCESS");
        processRun.GetProperty("status").GetString().ShouldBe("Succeeded");
        processRun.GetProperty("result").GetString().ShouldStartWith("process instance");

        // ---- 5. fault: Andon action + writes back (red lamp, panel message) ---------------------------
        await gateway.WriteToOpcServerAsync("InjectFault", "true");
        simulator.Simulation.GetBoolean("Status.Alarm").ShouldBeTrue();
        await gateway.PumpAsync();
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        (await gateway.ReadFromOpcServerAsync("AndonLamp")).ShouldBe("3");
        (await gateway.ReadFromOpcServerAsync("OperatorMessage")).ShouldBe("FAULT - maintenance called");
        var andonCalls = await admin.GetFromJsonAsync<JsonElement>("/api/v1/andon/calls?openOnly=true&take=200", MesApiFactory.Json);
        var andonMessages = andonCalls.EnumerateArray().Select(call => call.GetProperty("message").GetString()).ToList();
        andonMessages.ShouldContain(
            message => message != null && message.Contains("Press 1 fault: Simulated fault"),
            "Andon messages: " + string.Join(" | ", andonMessages));

        // Reset command, then the "fault cleared" group writes the green lamp.
        await RunManualGroupAsync(admin, demo, "SIM-CMD-RESET");
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        simulator.Simulation.GetBoolean("Status.Alarm").ShouldBeFalse();
        await gateway.PumpAsync();
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        (await gateway.ReadFromOpcServerAsync("AndonLamp")).ShouldBe("1");
        (await gateway.ReadFromOpcServerAsync("OperatorMessage")).ShouldBe("Fault cleared");

        // ---- 6. several values in one write action (recipe) ------------------------------------------
        await RunManualGroupAsync(admin, demo, "SIM-RECIPE");
        await RunProcessorUntilQuietAsync();
        await gateway.PumpAsync();
        (await gateway.ReadFromOpcServerAsync("RecipeNumber")).ShouldBe("2");
        (await gateway.ReadFromOpcServerAsync("TemperatureSetpoint")).ShouldBe("185");
        (await gateway.ReadFromOpcServerAsync("SpeedSetpoint")).ShouldBe("1500");

        // No run of the demo groups failed.
        foreach (var groupId in demo.ActionGroupIdsByCode.Values)
        {
            var runs = await ExecutionsAsync(admin, groupId);
            runs.ShouldNotContain(run => run.GetProperty("status").GetString() == "Failed");
        }
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private static string LogFile(string fileName) => Path.Combine(MesApiFactory.IntegratorLogDirectory, fileName);

    private static async Task RunManualGroupAsync(HttpClient client, OpcDemoResult demo, string groupCode)
    {
        var response = await client.PostAsync($"{Integrator}/action-groups/{demo.ActionGroupIdsByCode[groupCode]}/run", null);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<List<JsonElement>> ExecutionsAsync(HttpClient client, Guid groupId)
    {
        var runs = await client.GetFromJsonAsync<JsonElement>(
            $"{Integrator}/executions?actionGroupId={groupId}&take=200",
            MesApiFactory.Json);
        return runs.EnumerateArray().ToList();
    }

    /// <summary>Runs the action processor until a round does nothing (actions of one queue run one per round).</summary>
    private async Task RunProcessorUntilQuietAsync(bool firstRound = false)
    {
        var isFirstRound = firstRound;
        for (var round = 0; round < 8; round++)
        {
            using var scope = factory.Services.CreateScope();
            var tenantScope = scope.ServiceProvider.GetRequiredService<IBackgroundTenantScope>();
            var tenantId = (await tenantScope.ActiveTenantIdsAsync()).First();
            tenantScope.Enter(tenantId, "system:test");
            var processor = scope.ServiceProvider.GetRequiredService<IActionProcessor>();
            var result = await processor.RunAsync(isFirstRound, includeHousekeeping: false);
            isFirstRound = false;
            if (!result.DidAnything)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Plays the edge gateway: reads all tags from the OPC server with the real driver, uploads changed values to the
    /// MES and executes the write commands the MES answers with.
    /// </summary>
    private sealed class SimulatedGateway : IAsyncDisposable
    {
        private readonly HttpClient _gatewayClient;
        private readonly EdgeConnectionDefinition _connection;
        private readonly OpcUaDriver _driver;
        private readonly int _configurationVersion;
        private readonly Dictionary<Guid, string?> _lastUploadedValues = new();
        private readonly List<EdgeCommandResult> _pendingResults = new();

        private SimulatedGateway(
            HttpClient gatewayClient,
            EdgeConnectionDefinition connection,
            OpcUaDriver driver,
            int configurationVersion)
        {
            _gatewayClient = gatewayClient;
            _connection = connection;
            _driver = driver;
            _configurationVersion = configurationVersion;
        }

        public static async Task<SimulatedGateway> StartAsync(MesApiFactory factory, OpcDemoResult demo)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Add(EdgeProtocol.KeyHeader, demo.GatewayKey);
            var configuration = await client.GetFromJsonAsync<EdgeConfigurationDocument>(
                "/" + EdgeProtocol.ConfigurationPath,
                MesApiFactory.Json);
            var connection = configuration!.Connections.Single(definition => definition.Code == OpcDemoSettings.ConnectionCode);
            connection.Protocol.ShouldBe(MachineProtocol.OpcUa);
            var driver = new OpcUaDriver(connection, NullLogger<OpcUaDriver>.Instance);
            await driver.ConnectAsync(CancellationToken.None);
            return new SimulatedGateway(client, connection, driver, configuration.ConfigurationVersion);
        }

        /// <summary>One gateway cycle: read, upload what changed, run the commands that came back.</summary>
        public async Task PumpAsync()
        {
            var readings = await _driver.ReadAsync(_connection.Tags, CancellationToken.None);
            var samples = new List<EdgeSample>();
            foreach (var reading in readings)
            {
                // Time stamps grow from tag to tag, like the source time stamps of a real server read one after another.
                await Task.Delay(2);
                reading.Quality.ShouldBe(TagQuality.Good, $"reading of tag {reading.TagId}: {reading.Error}");
                if (_lastUploadedValues.TryGetValue(reading.TagId, out var lastValue) && lastValue == reading.Value)
                {
                    continue;
                }
                _lastUploadedValues[reading.TagId] = reading.Value;
                samples.Add(new EdgeSample(reading.TagId, reading.Value!, reading.Quality, DateTimeOffset.UtcNow));
            }

            var report = new EdgeConnectionReport(_connection.ConnectionId, ConnectionState.Connected, null, 0, DateTimeOffset.UtcNow);
            var upload = new EdgeUpload(
                Guid.NewGuid(), "opc-simulation-test", "test-host", _configurationVersion, 0, 0, null,
                samples, [report], _pendingResults.ToList());
            _pendingResults.Clear();
            var response = await _gatewayClient.PostAsJsonAsync("/" + EdgeProtocol.UploadPath, upload, MesApiFactory.Json);
            response.EnsureSuccessStatusCode();
            var answer = await response.Content.ReadFromJsonAsync<EdgeUploadResponse>(MesApiFactory.Json);

            foreach (var command in answer!.WriteCommands)
            {
                var tag = _connection.Tags.Single(definition => definition.TagId == command.TagId);
                try
                {
                    await _driver.WriteAsync(tag, command.Value, CancellationToken.None);
                    _pendingResults.Add(new EdgeCommandResult(command.CommandId, true, null, DateTimeOffset.UtcNow));
                }
                catch (Exception exception)
                {
                    _pendingResults.Add(new EdgeCommandResult(command.CommandId, false, exception.Message, DateTimeOffset.UtcNow));
                    throw;
                }
            }
        }

        public async Task<string?> ReadFromOpcServerAsync(string tagCode)
        {
            var tag = _connection.Tags.Single(definition => string.Equals(definition.Code, tagCode, StringComparison.OrdinalIgnoreCase));
            var readings = await _driver.ReadAsync([tag], CancellationToken.None);
            return readings.Single().Value;
        }

        public Task WriteToOpcServerAsync(string tagCode, string value)
        {
            var tag = _connection.Tags.Single(definition => string.Equals(definition.Code, tagCode, StringComparison.OrdinalIgnoreCase));
            return _driver.WriteAsync(tag, value, CancellationToken.None);
        }

        public async ValueTask DisposeAsync()
        {
            await _driver.DisposeAsync();
            _gatewayClient.Dispose();
        }
    }
}
