using System.Globalization;

namespace MES.OpcSimulator;

/// <summary>
/// The behaviour of the simulated press, independent of OPC UA so it can be tested on its own. Values change with
/// <see cref="Advance"/>; writes from a client go through <see cref="Write"/>, which also runs the handshakes
/// (a command is reset and acknowledged by the machine).
/// </summary>
public sealed class MachineSimulation
{
    private readonly object _lock = new();
    private readonly Dictionary<string, object> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _random;
    private double _secondsSinceLastPart;
    private double _clockSeconds;

    public MachineSimulation(int randomSeed = 42)
    {
        _random = new Random(randomSeed);
        foreach (var tag in SimulatedTagCatalog.All)
        {
            _values[tag.FullName] = tag.InitialValue;
        }
    }

    /// <summary>Raised after a value changed, with the tag's full name and the new value. Runs on the calling thread.</summary>
    public event Action<string, object>? ValueChanged;

    /// <summary>Current value of a tag.</summary>
    public object Get(string fullName)
    {
        lock (_lock)
        {
            return _values[fullName];
        }
    }

    public double GetDouble(string fullName) => Convert.ToDouble(Get(fullName), CultureInfo.InvariantCulture);

    public int GetInt32(string fullName) => Convert.ToInt32(Get(fullName), CultureInfo.InvariantCulture);

    public uint GetUInt32(string fullName) => Convert.ToUInt32(Get(fullName), CultureInfo.InvariantCulture);

    public bool GetBoolean(string fullName) => (bool)Get(fullName);

    public string GetString(string fullName) => (string)Get(fullName);

    /// <summary>A snapshot of all values, for display and tests.</summary>
    public IReadOnlyDictionary<string, object> Snapshot()
    {
        lock (_lock)
        {
            return new Dictionary<string, object>(_values, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// A client writes a tag. Read-only tags are refused by the node manager before this is called; here the value
    /// is converted to the tag's type, stored, and the machine reacts to commands.
    /// </summary>
    public void Write(string fullName, object clientValue)
    {
        var tag = SimulatedTagCatalog.Find(fullName);
        var typedValue = ConvertToType(clientValue, tag.DataType);
        var changes = new List<(string Name, object Value)>();
        lock (_lock)
        {
            SetInternal(tag.FullName, typedValue, changes);
            ReactToWrite(tag.FullName, typedValue, changes);
        }
        Publish(changes);
    }

    /// <summary>Moves the simulated machine forward by the given time.</summary>
    public void Advance(TimeSpan elapsed)
    {
        var elapsedSeconds = elapsed.TotalSeconds;
        var changes = new List<(string Name, object Value)>();
        lock (_lock)
        {
            _clockSeconds += elapsedSeconds;
            var state = Convert.ToInt32(_values["Status.State"], CultureInfo.InvariantCulture);
            if (state == SimulatedTagCatalog.StateRunning)
            {
                AdvanceRunning(elapsedSeconds, changes);
            }
            else
            {
                AdvanceStandstill(changes);
            }
            CheckTemperatureLimit(changes);
        }
        Publish(changes);
    }

    private void AdvanceRunning(double elapsedSeconds, List<(string Name, object Value)> changes)
    {
        var temperature = Convert.ToDouble(_values["Process.Temperature"], CultureInfo.InvariantCulture);
        var temperatureSetpoint = Convert.ToDouble(_values["Setpoints.TemperatureSetpoint"], CultureInfo.InvariantCulture);
        var temperatureNoise = (_random.NextDouble() - 0.5) * 0.6;
        var newTemperature = temperature + (temperatureSetpoint - temperature) * 0.15 + temperatureNoise;
        SetInternal("Process.Temperature", Math.Round(newTemperature, 2), changes);

        var speed = Convert.ToDouble(_values["Process.MotorSpeedRpm"], CultureInfo.InvariantCulture);
        var speedSetpoint = Convert.ToDouble(_values["Setpoints.SpeedSetpoint"], CultureInfo.InvariantCulture);
        var newSpeed = speed + (speedSetpoint - speed) * 0.3;
        SetInternal("Process.MotorSpeedRpm", Math.Round(newSpeed, 1), changes);

        var pressure = 5.0 + Math.Sin(_clockSeconds / 3.0) * 0.8 + (_random.NextDouble() - 0.5) * 0.1;
        SetInternal("Process.Pressure", Math.Round(pressure, 2), changes);

        var vibration = 1.2 + _random.NextDouble() * 0.6;
        SetInternal("Process.Vibration", Math.Round(vibration, 2), changes);

        var cycleTimeSeconds = Convert.ToDouble(_values["Counters.CycleTimeSeconds"], CultureInfo.InvariantCulture);
        if (cycleTimeSeconds < 0.1)
        {
            cycleTimeSeconds = 0.1;
        }
        _secondsSinceLastPart += elapsedSeconds;
        while (_secondsSinceLastPart >= cycleTimeSeconds)
        {
            _secondsSinceLastPart -= cycleTimeSeconds;
            ProducePart(changes);
        }
    }

    private void ProducePart(List<(string Name, object Value)> changes)
    {
        var isReject = _random.NextDouble() < 0.03;
        if (isReject)
        {
            var rejectCount = Convert.ToUInt32(_values["Counters.RejectCount"], CultureInfo.InvariantCulture);
            SetInternal("Counters.RejectCount", rejectCount + 1, changes);
        }
        else
        {
            var goodCount = Convert.ToUInt32(_values["Counters.GoodCount"], CultureInfo.InvariantCulture);
            SetInternal("Counters.GoodCount", goodCount + 1, changes);
        }
        var totalCount = Convert.ToUInt32(_values["Counters.TotalCount"], CultureInfo.InvariantCulture);
        SetInternal("Counters.TotalCount", totalCount + 1, changes);
    }

    private void AdvanceStandstill(List<(string Name, object Value)> changes)
    {
        var temperature = Convert.ToDouble(_values["Process.Temperature"], CultureInfo.InvariantCulture);
        var cooledTemperature = temperature + (25.0 - temperature) * 0.05;
        SetInternal("Process.Temperature", Math.Round(cooledTemperature, 2), changes);
        SetInternal("Process.MotorSpeedRpm", 0.0, changes);
        SetInternal("Process.Pressure", 0.0, changes);
        SetInternal("Process.Vibration", 0.0, changes);
    }

    private void CheckTemperatureLimit(List<(string Name, object Value)> changes)
    {
        var state = Convert.ToInt32(_values["Status.State"], CultureInfo.InvariantCulture);
        if (state == SimulatedTagCatalog.StateFault)
        {
            return;
        }
        var temperature = Convert.ToDouble(_values["Process.Temperature"], CultureInfo.InvariantCulture);
        var highLimit = Convert.ToDouble(_values["Setpoints.TemperatureHighLimit"], CultureInfo.InvariantCulture);
        if (temperature > highLimit)
        {
            EnterFault("Over temperature", changes);
        }
    }

    private void ReactToWrite(string fullName, object typedValue, List<(string Name, object Value)> changes)
    {
        var state = Convert.ToInt32(_values["Status.State"], CultureInfo.InvariantCulture);
        switch (fullName)
        {
            case "Commands.StartCommand" when (bool)typedValue:
                if (state != SimulatedTagCatalog.StateFault)
                {
                    SetState(SimulatedTagCatalog.StateRunning, changes);
                    AcknowledgeCommand(changes);
                }
                SetInternal("Commands.StartCommand", false, changes);
                break;
            case "Commands.StopCommand" when (bool)typedValue:
                SetState(SimulatedTagCatalog.StateStopped, changes);
                AcknowledgeCommand(changes);
                SetInternal("Commands.StopCommand", false, changes);
                break;
            case "Commands.ResetCommand" when (bool)typedValue:
                if (state == SimulatedTagCatalog.StateFault)
                {
                    SetState(SimulatedTagCatalog.StateStopped, changes);
                    SetInternal("Status.Alarm", false, changes);
                    SetInternal("Status.AlarmText", string.Empty, changes);
                    AcknowledgeCommand(changes);
                }
                SetInternal("Commands.ResetCommand", false, changes);
                break;
            case "Simulation.InjectFault" when (bool)typedValue:
                EnterFault("Simulated fault", changes);
                SetInternal("Simulation.InjectFault", false, changes);
                break;
        }
    }

    private void EnterFault(string alarmText, List<(string Name, object Value)> changes)
    {
        SetState(SimulatedTagCatalog.StateFault, changes);
        SetInternal("Status.Alarm", true, changes);
        SetInternal("Status.AlarmText", alarmText, changes);
    }

    private void SetState(int newState, List<(string Name, object Value)> changes)
    {
        SetInternal("Status.State", newState, changes);
        SetInternal("Status.Running", newState == SimulatedTagCatalog.StateRunning, changes);
    }

    private void AcknowledgeCommand(List<(string Name, object Value)> changes)
    {
        var acknowledged = Convert.ToInt32(_values["Commands.CommandAck"], CultureInfo.InvariantCulture);
        SetInternal("Commands.CommandAck", acknowledged + 1, changes);
    }

    private void SetInternal(string fullName, object value, List<(string Name, object Value)> changes)
    {
        if (_values.TryGetValue(fullName, out var current) && current.Equals(value))
        {
            return;
        }
        _values[fullName] = value;
        changes.Add((fullName, value));
    }

    private void Publish(List<(string Name, object Value)> changes)
    {
        var handler = ValueChanged;
        if (handler is null)
        {
            return;
        }
        foreach (var (name, value) in changes)
        {
            handler(name, value);
        }
    }

    private static object ConvertToType(object clientValue, SimulatedDataType dataType)
    {
        switch (dataType)
        {
            case SimulatedDataType.Boolean:
                return Convert.ToBoolean(clientValue, CultureInfo.InvariantCulture);
            case SimulatedDataType.Int32:
                return Convert.ToInt32(clientValue, CultureInfo.InvariantCulture);
            case SimulatedDataType.UInt32:
                return Convert.ToUInt32(clientValue, CultureInfo.InvariantCulture);
            case SimulatedDataType.Double:
                return Convert.ToDouble(clientValue, CultureInfo.InvariantCulture);
            default:
                return Convert.ToString(clientValue, CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }
}
