using MES.Domain.Common;
using MES.Domain.Machines;

namespace MES.UnitTests.Machines;

public sealed class SignalProcessingTests
{
    [Theory]
    [InlineData("1", AlarmCondition.Equal, "1", true)]
    [InlineData("1.0", AlarmCondition.Equal, "1", true)]
    [InlineData("true", AlarmCondition.Equal, "1", true)]
    [InlineData("OPEN", AlarmCondition.Equal, "open", true)]
    [InlineData("85.5", AlarmCondition.GreaterThan, "80", true)]
    [InlineData("80", AlarmCondition.GreaterThan, "80", false)]
    [InlineData("80", AlarmCondition.GreaterOrEqual, "80", true)]
    [InlineData("abc", AlarmCondition.GreaterThan, "80", false)]
    [InlineData("2", AlarmCondition.NotEqual, "1", true)]
    [InlineData("5", AlarmCondition.LessThan, "10", true)]
    public void Alarm_conditions_compare_numbers_and_text(string value, AlarmCondition condition, string threshold, bool expected)
    {
        var result = SignalProcessing.Evaluate(condition, value, threshold);

        result.ShouldBe(expected);
    }

    [Fact]
    public void Scaling_converts_raw_values_and_back()
    {
        var engineeringValue = SignalProcessing.Scale("1234", TagDataType.Int16, 0.1m, -10m);
        engineeringValue.ShouldBe("113.4");

        var rawValue = SignalProcessing.Unscale("113.4", TagDataType.Int16, 0.1m, -10m);
        rawValue.ShouldBe("1234");
    }

    [Fact]
    public void Scaling_leaves_booleans_and_text_unchanged()
    {
        SignalProcessing.Scale("true", TagDataType.Boolean, 10m, 5m).ShouldBe("true");
        SignalProcessing.Scale("OK", TagDataType.String, 10m, 5m).ShouldBe("OK");
    }

    [Fact]
    public void Writing_text_to_a_numeric_tag_is_rejected()
    {
        Should.Throw<DomainException>(() => SignalProcessing.Unscale("fast", TagDataType.Int32, 1m, 0m));
    }

    [Theory]
    [InlineData(null, 5, 0)]
    [InlineData(10, 13, 3)]
    [InlineData(10, 10, 0)]
    [InlineData(65530, 4, 4)]
    public void Counter_increment_handles_baseline_and_reset(int? previous, int current, int expected)
    {
        decimal? previousValue = previous;

        var increment = SignalProcessing.CounterIncrement(previousValue, current);

        increment.ShouldBe(expected);
    }

    [Theory]
    [InlineData(false, true, false, false, MachineState.Offline)]
    [InlineData(true, true, true, false, MachineState.Down)]
    [InlineData(true, true, false, true, MachineState.Setup)]
    [InlineData(true, true, false, false, MachineState.Running)]
    [InlineData(true, false, false, false, MachineState.Idle)]
    public void Machine_state_follows_priority_offline_down_setup_running_idle(
        bool isConnected,
        bool isRunning,
        bool hasFault,
        bool isInSetup,
        MachineState expected)
    {
        var state = SignalProcessing.DeriveState(isConnected, isRunning, hasFault, isInSetup);

        state.ShouldBe(expected);
    }

    [Fact]
    public void Machine_state_is_unknown_without_state_signals()
    {
        SignalProcessing.DeriveState(true, null, null, null).ShouldBe(MachineState.Unknown);
    }

    [Theory]
    [InlineData(null, "5", 1, true)]
    [InlineData("5", "5.5", 1, false)]
    [InlineData("5", "6", 1, true)]
    [InlineData("5", "5.1", 0, true)]
    [InlineData("a", "b", 1, true)]
    public void Deadband_suppresses_small_changes(string? previous, string current, int deadband, bool expected)
    {
        SignalProcessing.ExceedsDeadband(previous, current, deadband).ShouldBe(expected);
    }
}
