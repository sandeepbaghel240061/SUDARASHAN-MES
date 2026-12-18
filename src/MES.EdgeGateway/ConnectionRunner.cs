using System.Threading.Channels;
using MES.Domain.Machines;
using MES.MachineIntegration.Drivers;
using MES.MachineIntegration.Edge;

namespace MES.EdgeGateway;

/// <summary>Where a connection runner delivers values (the offline buffer) and asks for an early upload.</summary>
public interface ISampleSink
{
    void Add(IReadOnlyList<EdgeSample> samples);

    /// <summary>Asks the uploader to send now instead of at the next interval (urgent tags such as handshake triggers).</summary>
    void RequestImmediateUpload();
}

/// <summary>
/// Runs one machine connection: connects, polls the tags, forwards changed values, executes write commands and
/// reconnects with a growing delay (minimum to maximum) after a failure. The MES never relies on this for safety:
/// safety functions stay in the machine's own safety system.
/// </summary>
public sealed class ConnectionRunner : IAsyncDisposable
{
    private readonly EdgeConnectionDefinition _connection;
    private readonly IDriverFactory _driverFactory;
    private readonly bool _allowSimulation;
    private readonly ISampleSink _sink;
    private readonly GatewayCommandLedger _commandLedger;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _refreshUnchangedValuesAfter;
    private readonly ILogger _logger;

    private readonly Channel<EdgeWriteCommand> _writeCommands = Channel.CreateUnbounded<EdgeWriteCommand>();
    private readonly Dictionary<Guid, EdgeTagDefinition> _tagsById;
    private readonly IReadOnlyList<EdgeTagDefinition> _readableTags;
    private readonly Dictionary<Guid, LastSentValue> _lastSentValues = new();
    private readonly CancellationTokenSource _stopSource = new();
    private readonly Lock _statusLock = new();

    private Task? _runTask;
    private ConnectionState _state = ConnectionState.Unknown;
    private string? _lastError;
    private int _reconnectCount;
    private DateTimeOffset _stateChangedAtUtc;

    private sealed record LastSentValue(string Value, TagQuality Quality, DateTimeOffset SentAtUtc);

    public ConnectionRunner(
        EdgeConnectionDefinition connection,
        IDriverFactory driverFactory,
        bool allowSimulation,
        ISampleSink sink,
        GatewayCommandLedger commandLedger,
        TimeProvider timeProvider,
        TimeSpan refreshUnchangedValuesAfter,
        ILogger logger)
    {
        _connection = connection;
        _driverFactory = driverFactory;
        _allowSimulation = allowSimulation;
        _sink = sink;
        _commandLedger = commandLedger;
        _timeProvider = timeProvider;
        _refreshUnchangedValuesAfter = refreshUnchangedValuesAfter;
        _logger = logger;
        _stateChangedAtUtc = timeProvider.GetUtcNow();

        _tagsById = new Dictionary<Guid, EdgeTagDefinition>();
        var readableTags = new List<EdgeTagDefinition>();
        foreach (var tag in connection.Tags)
        {
            _tagsById[tag.TagId] = tag;
            if (tag.Access != TagAccess.Write)
            {
                readableTags.Add(tag);
            }
        }
        _readableTags = readableTags;
    }

    public Guid ConnectionId => _connection.ConnectionId;

    public void Start()
    {
        _runTask = Task.Run(() => RunAsync(_stopSource.Token));
    }

    /// <summary>Queues a write command for this connection. It is executed between two polls.</summary>
    public void QueueWrite(EdgeWriteCommand command)
    {
        _writeCommands.Writer.TryWrite(command);
    }

    public EdgeConnectionReport Report()
    {
        lock (_statusLock)
        {
            return new EdgeConnectionReport(_connection.ConnectionId, _state, _lastError, _reconnectCount, _stateChangedAtUtc);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stopSource.CancelAsync();
        if (_runTask is not null)
        {
            try
            {
                await _runTask;
            }
            catch (OperationCanceledException)
            {
                // Expected on stop.
            }
        }
        _stopSource.Dispose();
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        var reconnectDelay = TimeSpan.FromSeconds(Math.Max(1, _connection.ReconnectMinimumSeconds));
        var maximumReconnectDelay = TimeSpan.FromSeconds(Math.Max(_connection.ReconnectMinimumSeconds, _connection.ReconnectMaximumSeconds));
        var isFirstAttempt = true;

        while (!stoppingToken.IsCancellationRequested)
        {
            IProtocolDriver? driver = null;
            try
            {
                if (!isFirstAttempt)
                {
                    lock (_statusLock)
                    {
                        _reconnectCount = _reconnectCount + 1;
                    }
                }
                isFirstAttempt = false;

                SetState(ConnectionState.Connecting, error: null);
                driver = _driverFactory.Create(_connection, _allowSimulation);
                await driver.ConnectAsync(stoppingToken);
                SetState(ConnectionState.Connected, error: null);
                _logger.LogInformation("Connection {Connection} ({Machine}) is connected.", _connection.Code, _connection.MachineCode);
                reconnectDelay = TimeSpan.FromSeconds(Math.Max(1, _connection.ReconnectMinimumSeconds));

                await PollUntilFailureAsync(driver, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Connection {Connection} ({Machine}) failed: {Error}. Retrying in {Delay} s.",
                    _connection.Code,
                    _connection.MachineCode,
                    exception.Message,
                    reconnectDelay.TotalSeconds);
                SetState(ConnectionState.Faulted, exception.Message);
                MarkAllTagsBad(exception.Message);
            }
            finally
            {
                if (driver is not null)
                {
                    await DisposeQuietlyAsync(driver);
                }
            }

            try
            {
                await Task.Delay(reconnectDelay, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            var doubledDelay = reconnectDelay * 2;
            if (doubledDelay > maximumReconnectDelay)
            {
                reconnectDelay = maximumReconnectDelay;
            }
            else
            {
                reconnectDelay = doubledDelay;
            }
        }

        SetState(ConnectionState.Disconnected, error: null);
    }

    private async Task PollUntilFailureAsync(IProtocolDriver driver, CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromMilliseconds(Math.Max(50, _connection.PollingIntervalMilliseconds));
        while (!stoppingToken.IsCancellationRequested)
        {
            await ExecuteQueuedWritesAsync(driver, stoppingToken);

            if (_readableTags.Count > 0)
            {
                var readings = await driver.ReadAsync(_readableTags, stoppingToken);
                ForwardChangedValues(readings);
            }

            await WaitForNextPollAsync(pollingInterval, stoppingToken);
        }
    }

    /// <summary>Waits for the polling interval, or less when a write command arrives.</summary>
    private async Task WaitForNextPollAsync(TimeSpan pollingInterval, CancellationToken stoppingToken)
    {
        using var waitSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var delayTask = Task.Delay(pollingInterval, _timeProvider, waitSource.Token);
        var writeArrivedTask = _writeCommands.Reader.WaitToReadAsync(waitSource.Token).AsTask();
        await Task.WhenAny(delayTask, writeArrivedTask);
        await waitSource.CancelAsync();
        stoppingToken.ThrowIfCancellationRequested();
    }

    private async Task ExecuteQueuedWritesAsync(IProtocolDriver driver, CancellationToken stoppingToken)
    {
        while (_writeCommands.Reader.TryRead(out var command))
        {
            var nowUtc = _timeProvider.GetUtcNow();
            if (!_commandLedger.TryBegin(command.CommandId, nowUtc))
            {
                continue;
            }

            if (nowUtc > command.ExpiresAtUtc)
            {
                // A late write may no longer be safe (the machine state has moved on), so it is never executed.
                RecordCommandResult(command, succeeded: false, "The command expired before the gateway could execute it.");
                continue;
            }
            if (!_tagsById.TryGetValue(command.TagId, out var tag))
            {
                RecordCommandResult(command, succeeded: false, "The tag is not configured on this connection.");
                continue;
            }
            if (tag.Access == TagAccess.Read)
            {
                RecordCommandResult(command, succeeded: false, "The tag is read-only.");
                continue;
            }

            string rawValue;
            try
            {
                rawValue = SignalProcessing.Unscale(command.Value, tag.DataType, tag.ScaleFactor, tag.Offset);
            }
            catch (Exception exception)
            {
                RecordCommandResult(command, succeeded: false, exception.Message);
                continue;
            }

            try
            {
                await driver.WriteAsync(tag, rawValue, stoppingToken);
                RecordCommandResult(command, succeeded: true, error: null);
                _logger.LogInformation(
                    "Wrote {Value} to tag {Tag} on {Connection} (command {CommandId}).",
                    command.Value,
                    tag.Code,
                    _connection.Code,
                    command.CommandId);
            }
            catch (DriverConnectionException exception)
            {
                RecordCommandResult(command, succeeded: false, exception.Message);
                throw;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                RecordCommandResult(command, succeeded: false, exception.Message);
            }
            _sink.RequestImmediateUpload();
        }
    }

    private void RecordCommandResult(EdgeWriteCommand command, bool succeeded, string? error)
    {
        var result = new EdgeCommandResult(command.CommandId, succeeded, error, _timeProvider.GetUtcNow());
        _commandLedger.RecordResult(result);
    }

    internal void ForwardChangedValues(IReadOnlyList<DriverReading> readings)
    {
        var samplesToSend = new List<EdgeSample>();
        var hasUrgentChange = false;
        var nowUtc = _timeProvider.GetUtcNow();

        foreach (var reading in readings)
        {
            if (!_tagsById.TryGetValue(reading.TagId, out var tag))
            {
                continue;
            }

            string engineeringValue;
            if (reading.Value is null)
            {
                engineeringValue = "";
            }
            else
            {
                engineeringValue = SignalProcessing.Scale(reading.Value, tag.DataType, tag.ScaleFactor, tag.Offset);
            }

            if (!ShouldSend(tag, engineeringValue, reading.Quality, nowUtc))
            {
                continue;
            }

            _lastSentValues[tag.TagId] = new LastSentValue(engineeringValue, reading.Quality, nowUtc);
            samplesToSend.Add(new EdgeSample(tag.TagId, engineeringValue, reading.Quality, reading.TimestampUtc));
            if (tag.IsUrgent)
            {
                hasUrgentChange = true;
            }
        }

        if (samplesToSend.Count > 0)
        {
            _sink.Add(samplesToSend);
        }
        if (hasUrgentChange)
        {
            _sink.RequestImmediateUpload();
        }
    }

    private bool ShouldSend(EdgeTagDefinition tag, string engineeringValue, TagQuality quality, DateTimeOffset nowUtc)
    {
        if (!_lastSentValues.TryGetValue(tag.TagId, out var lastSent))
        {
            return true;
        }
        if (lastSent.Quality != quality)
        {
            return true;
        }
        if (quality != TagQuality.Good)
        {
            // A bad value is reported once, not every poll.
            return false;
        }
        if (SignalProcessing.ExceedsDeadband(lastSent.Value, engineeringValue, tag.Deadband))
        {
            return true;
        }
        var timeSinceLastSent = nowUtc - lastSent.SentAtUtc;
        return timeSinceLastSent >= _refreshUnchangedValuesAfter;
    }

    private void MarkAllTagsBad(string error)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var badReadings = new List<DriverReading>();
        foreach (var tag in _readableTags)
        {
            badReadings.Add(DriverReading.Bad(tag.TagId, nowUtc, error));
        }
        ForwardChangedValues(badReadings);
    }

    private void SetState(ConnectionState state, string? error)
    {
        lock (_statusLock)
        {
            if (_state != state)
            {
                _stateChangedAtUtc = _timeProvider.GetUtcNow();
            }
            _state = state;
            _lastError = error;
        }
    }

    private async Task DisposeQuietlyAsync(IProtocolDriver driver)
    {
        try
        {
            await driver.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Closing the driver of {Connection} failed.", _connection.Code);
        }
    }
}
