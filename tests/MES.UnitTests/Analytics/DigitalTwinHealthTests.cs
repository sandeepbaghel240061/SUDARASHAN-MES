using MES.Analytics;
using MES.Domain.Machines;

namespace MES.UnitTests.Analytics;

public class DigitalTwinHealthTests
{
    [Theory]
    [InlineData(MachineState.Running, TwinHealth.Ok)]
    [InlineData(MachineState.Idle, TwinHealth.Ok)]
    [InlineData(MachineState.Setup, TwinHealth.Warning)]
    [InlineData(MachineState.Down, TwinHealth.Critical)]
    [InlineData(MachineState.Offline, TwinHealth.Unknown)]
    [InlineData(MachineState.Unknown, TwinHealth.Unknown)]
    public void Health_follows_the_machine_state(MachineState state, TwinHealth expected)
    {
        DigitalTwinService.MachineHealth(state, []).ShouldBe(expected);
    }

    [Fact]
    public void A_machine_without_a_status_is_unknown()
    {
        DigitalTwinService.MachineHealth(null, []).ShouldBe(TwinHealth.Unknown);
    }

    [Fact]
    public void An_unanswered_andon_call_is_critical_and_an_acknowledged_one_is_a_warning()
    {
        DigitalTwinService.MachineHealth(MachineState.Running, [AndonStatus.Open]).ShouldBe(TwinHealth.Critical);
        DigitalTwinService.MachineHealth(MachineState.Running, [AndonStatus.Acknowledged]).ShouldBe(TwinHealth.Warning);
        DigitalTwinService.MachineHealth(MachineState.Down, [AndonStatus.Acknowledged]).ShouldBe(TwinHealth.Critical);
        DigitalTwinService.MachineHealth(MachineState.Offline, [AndonStatus.Acknowledged]).ShouldBe(TwinHealth.Warning);
    }
}
