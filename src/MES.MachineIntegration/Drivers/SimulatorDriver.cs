using System.Globalization;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;

namespace MES.MachineIntegration.Drivers;

/// <summary>
/// Simulated machine for development and test environments only (the gateway refuses it unless simulation is
/// allowed). It cycles every "cycleSeconds" (option, default 5): good count +1 per cycle while running, a scrap every
/// "scrapEvery" cycles (default 20), a fault of "faultCycles" (default 3) cycles every "faultEvery" cycles
/// (default 50, 0 = never), plus heartbeat, temperature and a "memory" signal that returns the last written value.
/// Values follow the wall clock, so they continue across reconnects.
/// </summary>
public sealed class SimulatorDriver : IProtocolDriver
{
    private readonly double _cycleSeconds;
    private readonly int _scrapEvery;
    private readonly int _faultEvery;
    private readonly int _faultCycles;
    private readonly DateTimeOffset _epoch;
    private readonly Dictionary<Guid, string> _memoryByTag = [];
    private bool _isConnected;

    public SimulatorDriver(EdgeConnectionDefinition connection)
        : this(connection, DateTimeOffset.UtcNow)
    {
    }

    public SimulatorDriver(EdgeConnectionDefinition connection, DateTimeOffset epoch)
    {
        var options = new DriverOptions(connection.OptionsJson);
        _cycleSeconds = Math.Max(0.1, options.GetInt("cycleMilliseconds", 5000) / 1000.0);
        _scrapEvery = Math.Max(0, options.GetInt("scrapEvery", 20));
        _faultEvery = Math.Max(0, options.GetInt("faultEvery", 50));
        _faultCycles = Math.Max(1, options.GetInt("faultCycles", 3));
        _epoch = epoch;
    }

    public bool IsConnected => _isConnected;

    public Task ConnectAsync(CancellationToken cancellationToken)
    {
        _isConnected = true;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var readings = new List<DriverReading>(tags.Count);
        foreach (var tag in tags)
        {
            var value = ValueAt(tag, now);
            readings.Add(new DriverReading(tag.TagId, value, TagQuality.Good, now));
        }
        return Task.FromResult<IReadOnlyList<DriverReading>>(readings);
    }

    public Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken)
    {
        _memoryByTag[tag.TagId] = rawValue;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _isConnected = false;
        return ValueTask.CompletedTask;
    }

    /// <summary>The simulated value of a tag at a point in time.</summary>
    public string ValueAt(EdgeTagDefinition tag, DateTimeOffset atUtc)
    {
        var elapsedSeconds = Math.Max(0, (atUtc - _epoch).TotalSeconds);
        var cycleNumber = (long)(elapsedSeconds / _cycleSeconds);
        var isFaulted = IsFaultCycle(cycleNumber);
        var producingCycles = CountProducingCycles(cycleNumber);
        var signal = tag.Address.Trim().ToLowerInvariant();

        switch (signal)
        {
            case "running":
                return isFaulted ? "false" : "true";
            case "fault":
                return isFaulted ? "true" : "false";
            case "setup":
                return "false";
            case "good-count":
                var scrapCount = CountScrap(producingCycles);
                return (producingCycles - scrapCount).ToString(CultureInfo.InvariantCulture);
            case "scrap-count":
                return CountScrap(producingCycles).ToString(CultureInfo.InvariantCulture);
            case "cycle-time":
                var variation = Math.Sin(cycleNumber) * 0.05 * _cycleSeconds;
                return (_cycleSeconds + variation).ToString("0.###", CultureInfo.InvariantCulture);
            case "heartbeat":
                return ((long)elapsedSeconds % 2 == 0) ? "true" : "false";
            case "temperature":
                var temperature = 65.0 + 8.0 * Math.Sin(elapsedSeconds / 60.0);
                return temperature.ToString("0.0", CultureInfo.InvariantCulture);
            case "memory":
                return _memoryByTag.TryGetValue(tag.TagId, out var remembered) ? remembered : "0";
            default:
                return "0";
        }
    }

    private bool IsFaultCycle(long cycleNumber)
    {
        if (_faultEvery == 0)
        {
            return false;
        }
        var positionInPeriod = cycleNumber % _faultEvery;
        return positionInPeriod >= _faultEvery - _faultCycles;
    }

    private long CountProducingCycles(long completedCycles)
    {
        if (_faultEvery == 0)
        {
            return completedCycles;
        }
        var fullPeriods = completedCycles / _faultEvery;
        var producingPerPeriod = _faultEvery - Math.Min(_faultCycles, _faultEvery);
        var remainder = completedCycles % _faultEvery;
        var producingInRemainder = Math.Min(remainder, producingPerPeriod);
        return fullPeriods * producingPerPeriod + producingInRemainder;
    }

    private long CountScrap(long producingCycles)
    {
        if (_scrapEvery == 0)
        {
            return 0;
        }
        return producingCycles / _scrapEvery;
    }
}
