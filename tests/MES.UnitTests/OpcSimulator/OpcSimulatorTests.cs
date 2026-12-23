using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Integrator;
using MES.OpcSimulator;
using MES.OpcSimulator.Provisioning;

namespace MES.UnitTests.OpcSimulator;

/// <summary>The simulated machine and the demo configuration, without a network or a database.</summary>
public sealed class OpcSimulatorTests
{
    private static string Tag(string group, string name) => $"{group}.{name}";

    [Fact]
    public void Every_simulated_tag_has_a_node_id_the_MES_accepts()
    {
        foreach (var tag in SimulatedTagCatalog.All)
        {
            var access = tag.IsWritable ? TagAccess.ReadWrite : TagAccess.Read;
            var dataType = tag.DataType switch
            {
                SimulatedDataType.Boolean => TagDataType.Boolean,
                SimulatedDataType.Int32 => TagDataType.Int32,
                SimulatedDataType.UInt32 => TagDataType.UInt32,
                SimulatedDataType.Double => TagDataType.Float64,
                _ => TagDataType.String,
            };
            Should.NotThrow(() => TagAddress.Validate(MachineProtocol.OpcUa, SimulatedTagCatalog.NodeIdText(tag), dataType, access));
        }
        SimulatedTagCatalog.All.Select(tag => tag.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            .ShouldBe(SimulatedTagCatalog.All.Count, "tag names must be unique because the demo uses them as tag codes");
    }

    [Fact]
    public void A_stopped_machine_makes_no_parts_and_a_running_machine_does()
    {
        var simulation = new MachineSimulation();
        simulation.Advance(TimeSpan.FromSeconds(60));
        simulation.GetUInt32("Counters.TotalCount").ShouldBe(0u);

        simulation.Write("Commands.StartCommand", true);
        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateRunning);
        for (var step = 0; step < 30; step++)
        {
            simulation.Advance(TimeSpan.FromSeconds(2));
        }

        simulation.GetUInt32("Counters.TotalCount").ShouldBe(30u);
        (simulation.GetUInt32("Counters.GoodCount") + simulation.GetUInt32("Counters.RejectCount")).ShouldBe(30u);
        simulation.GetDouble("Process.Temperature").ShouldBeGreaterThan(100.0);
        simulation.GetDouble("Process.MotorSpeedRpm").ShouldBeGreaterThan(500.0);
    }

    [Fact]
    public void Commands_are_acknowledged_and_reset_by_the_machine()
    {
        var simulation = new MachineSimulation();

        simulation.Write("Commands.StartCommand", true);
        simulation.GetBoolean("Commands.StartCommand").ShouldBeFalse();
        simulation.GetInt32("Commands.CommandAck").ShouldBe(1);
        simulation.GetBoolean("Status.Running").ShouldBeTrue();

        simulation.Write("Commands.StopCommand", true);
        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateStopped);
        simulation.GetInt32("Commands.CommandAck").ShouldBe(2);
        simulation.GetBoolean("Status.Running").ShouldBeFalse();
    }

    [Fact]
    public void A_fault_stops_the_machine_refuses_start_and_is_cleared_by_reset()
    {
        var simulation = new MachineSimulation();
        simulation.Write("Commands.StartCommand", true);

        simulation.Write("Simulation.InjectFault", true);
        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateFault);
        simulation.GetBoolean("Status.Alarm").ShouldBeTrue();
        simulation.GetString("Status.AlarmText").ShouldBe("Simulated fault");

        var acknowledgedBefore = simulation.GetInt32("Commands.CommandAck");
        simulation.Write("Commands.StartCommand", true);
        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateFault);
        simulation.GetInt32("Commands.CommandAck").ShouldBe(acknowledgedBefore);

        simulation.Write("Commands.ResetCommand", true);
        simulation.GetBoolean("Status.Alarm").ShouldBeFalse();
        simulation.GetString("Status.AlarmText").ShouldBe(string.Empty);
        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateStopped);
    }

    [Fact]
    public void Too_high_a_temperature_makes_the_machine_fault()
    {
        var simulation = new MachineSimulation();
        simulation.Write("Setpoints.TemperatureHighLimit", 100.0);
        simulation.Write("Commands.StartCommand", true);

        for (var step = 0; step < 60 && simulation.GetInt32("Status.State") == SimulatedTagCatalog.StateRunning; step++)
        {
            simulation.Advance(TimeSpan.FromSeconds(1));
        }

        simulation.GetInt32("Status.State").ShouldBe(SimulatedTagCatalog.StateFault);
        simulation.GetString("Status.AlarmText").ShouldBe("Over temperature");
    }

    [Fact]
    public void Changes_are_announced_with_the_new_values()
    {
        var simulation = new MachineSimulation();
        var changes = new List<(string Name, object Value)>();
        simulation.ValueChanged += (name, value) => changes.Add((name, value));

        simulation.Write("Commands.OperatorMessage", "hello");

        changes.ShouldContain(change => change.Name == Tag("Commands", "OperatorMessage") && (string)change.Value == "hello");
    }

    [Fact]
    public void The_demo_action_groups_use_every_trigger_and_every_action_type_and_all_their_formulas_are_valid()
    {
        var groups = OpcDemoActionGroups.Build(Guid.NewGuid());
        var serializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        groups.Any(group => group.ExecuteOnStartup).ShouldBeTrue();
        groups.Any(group => group.ExecuteOnShutdown).ShouldBeTrue();
        groups.Any(group => group.ExecuteOnRefresh).ShouldBeTrue();
        groups.Any(group => group.IntervalSeconds.HasValue && group.IntervalCondition is null).ShouldBeTrue();
        groups.Any(group => group.IntervalSeconds.HasValue && group.IntervalCondition is not null).ShouldBeTrue();
        groups.Any(group => group.ExecuteOnPointChange && group.ChangeCondition is null).ShouldBeTrue();
        groups.Any(group => group.ExecuteOnPointChange && group.ChangeCondition is not null).ShouldBeTrue();
        groups.Any(group => !group.ExecuteOnStartup && !group.ExecuteOnPointChange && group.IntervalSeconds is null)
            .ShouldBeTrue("manual groups");

        var typesUsed = groups.SelectMany(group => group.Actions).Select(action => action.Type).Distinct().ToList();
        typesUsed.Order().ShouldBe(["InvokeProcess", "LogToFile", "RaiseAndon", "WriteTags"]);

        foreach (var group in groups)
        {
            group.Code.ShouldNotBeNullOrWhiteSpace();
            foreach (var condition in new[] { group.IntervalCondition, group.ChangeCondition })
            {
                if (condition is not null)
                {
                    Should.NotThrow(() => ActionParameters.ParseFormula(condition, group.Code));
                }
            }
            foreach (var action in group.Actions)
            {
                var actionType = Enum.Parse<ActionType>(action.Type);
                var parametersJson = JsonSerializer.Serialize(action.Parameters, serializerOptions);
                var (_, readAliases) = Should.NotThrow(() => ActionParameters.Validate(actionType, parametersJson));
                foreach (var alias in readAliases)
                {
                    var pointCodesOfGroup = group.PointTagCodes.Select(OpcDemoActionGroups.Alias).ToList();
                    pointCodesOfGroup.ShouldContain(alias, $"{group.Code}/{action.Code} reads {alias}, which is not a point of the group");
                }
            }
        }
    }
}
