using System.Reflection;
using System.Text.Json;
using MES.EdgeGateway.Integrator;
using MES.MachineIntegration.Drivers;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Options;

namespace MES.EdgeGateway;

/// <summary>
/// The edge gateway: fetches its configuration from the MES (remote configuration, cached on disk so the gateway
/// can start while the MES is unreachable), runs one <see cref="ConnectionRunner"/> per machine connection, buffers
/// all values on disk and uploads them in batches (store and forward). Write commands come back in the upload
/// response and are handed to the right connection.
/// </summary>
public sealed class EdgeGatewayWorker : BackgroundService, ISampleSink
{
    private readonly IMesServerClient _server;
    private readonly SampleBuffer _buffer;
    private readonly GatewayCommandLedger _commandLedger;
    private readonly EdgeIntegratorEngine _integrator;
    private readonly EdgeWriteDispatcher _writeDispatcher;
    private readonly IDriverFactory _driverFactory;
    private readonly EdgeGatewayOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<EdgeGatewayWorker> _logger;
    private readonly SemaphoreSlim _uploadSignal = new(0, 1);
    private readonly Dictionary<Guid, ConnectionRunner> _runners = new();
    private readonly string _configurationCachePath;
    private readonly string _agentVersion;

    private EdgeConfigurationDocument? _configuration;
    private DateTimeOffset _lastConfigurationCheckUtc = DateTimeOffset.MinValue;
    private bool _configurationRefreshRequested;

    public EdgeGatewayWorker(
        IMesServerClient server,
        SampleBuffer buffer,
        GatewayCommandLedger commandLedger,
        EdgeIntegratorEngine integrator,
        EdgeWriteDispatcher writeDispatcher,
        IDriverFactory driverFactory,
        IOptions<EdgeGatewayOptions> options,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory)
    {
        _server = server;
        _buffer = buffer;
        _commandLedger = commandLedger;
        _integrator = integrator;
        _writeDispatcher = writeDispatcher;
        _driverFactory = driverFactory;
        _options = options.Value;
        _timeProvider = timeProvider;
        _loggerFactory = loggerFactory;
        _logger = loggerFactory.CreateLogger<EdgeGatewayWorker>();
        Directory.CreateDirectory(_options.DataDirectory);
        _configurationCachePath = Path.Combine(_options.DataDirectory, "configuration.json");

        var assemblyVersion = typeof(EdgeGatewayWorker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        if (assemblyVersion is null)
        {
            _agentVersion = "unknown";
        }
        else
        {
            _agentVersion = assemblyVersion.InformationalVersion;
        }
    }

    public void Add(IReadOnlyList<EdgeSample> samples)
    {
        _buffer.Add(samples);
        _integrator.OnSamples(samples);
    }

    public void RequestImmediateUpload()
    {
        if (_uploadSignal.CurrentCount == 0)
        {
            try
            {
                _uploadSignal.Release();
            }
            catch (SemaphoreFullException)
            {
                // Already signalled.
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Edge gateway starting. MES: {ServerUrl}. Data folder: {DataDirectory}.",
            _options.ServerUrl,
            Path.GetFullPath(_options.DataDirectory));

        var cachedConfiguration = LoadCachedConfiguration();
        if (cachedConfiguration is not null)
        {
            _logger.LogInformation("Starting with the cached configuration (version {Version}).", cachedConfiguration.ConfigurationVersion);
            await ApplyConfigurationAsync(cachedConfiguration);
        }

        var integratorLoop = RunIntegratorLoopAsync(stoppingToken);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await RefreshConfigurationIfDueAsync(stoppingToken);
                await UploadBufferedDataAsync(stoppingToken);
                await WaitForNextUploadAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping.
        }
        finally
        {
            await integratorLoop;
            await RunIntegratorShutdownAsync();
            await StopAllRunnersAsync();
        }
    }

    /// <summary>Carries out the Machine Integrator work (interval triggers, queue) once a second.</summary>
    private async Task RunIntegratorLoopAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _integrator.RunRoundAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "A round of the Machine Integrator failed.");
                }
                await Task.Delay(TimeSpan.FromSeconds(1), _timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping.
        }
    }

    private async Task RunIntegratorShutdownAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await _integrator.RunShutdownAsync(timeout.Token);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("The shut-down action groups could not run: {Error}", exception.Message);
        }
    }

    private async Task RefreshConfigurationIfDueAsync(CancellationToken stoppingToken)
    {
        var nowUtc = _timeProvider.GetUtcNow();
        var checkInterval = TimeSpan.FromSeconds(30);
        if (_configuration is not null)
        {
            checkInterval = TimeSpan.FromSeconds(Math.Max(5, _configuration.Transfer.ConfigurationCheckSeconds));
        }
        var isDue = nowUtc - _lastConfigurationCheckUtc >= checkInterval;
        if (!isDue && !_configurationRefreshRequested)
        {
            return;
        }

        _lastConfigurationCheckUtc = nowUtc;
        try
        {
            var latestConfiguration = await _server.GetConfigurationAsync(stoppingToken);
            _configurationRefreshRequested = false;
            var hasChanged = _configuration is null
                || _configuration.ConfigurationVersion != latestConfiguration.ConfigurationVersion
                || _configuration.IsEnabled != latestConfiguration.IsEnabled;
            if (hasChanged)
            {
                _logger.LogInformation("Applying configuration version {Version} ({Count} connections).",
                    latestConfiguration.ConfigurationVersion,
                    latestConfiguration.Connections.Count);
                await ApplyConfigurationAsync(latestConfiguration);
                SaveCachedConfiguration(latestConfiguration);
            }
        }
        catch (GatewayRejectedException exception)
        {
            _logger.LogError("{Message} Stopping all connections until a valid key is configured.", exception.Message);
            await StopAllRunnersAsync();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Could not fetch the configuration from the MES: {Error}", exception.Message);
        }
    }

    private async Task ApplyConfigurationAsync(EdgeConfigurationDocument configuration)
    {
        await StopAllRunnersAsync();
        _configuration = configuration;
        if (!configuration.IsEnabled)
        {
            _logger.LogWarning("The gateway is disabled in the MES. No machine is polled.");
            _integrator.Deactivate();
            return;
        }

        var allowSimulation = configuration.AllowSimulation && _options.AllowSimulation;
        var refreshUnchangedValuesAfter = TimeSpan.FromSeconds(Math.Max(10, _options.RefreshUnchangedValuesSeconds));
        foreach (var connection in configuration.Connections)
        {
            var runner = new ConnectionRunner(
                connection,
                _driverFactory,
                allowSimulation,
                this,
                _commandLedger,
                _timeProvider,
                refreshUnchangedValuesAfter,
                _loggerFactory.CreateLogger($"MES.EdgeGateway.Connection.{connection.Code}"));
            _runners[connection.ConnectionId] = runner;
            runner.Start();
        }
        _writeDispatcher.SetRunners(_runners.Values);
        _integrator.ApplyConfiguration(configuration);
    }

    private async Task StopAllRunnersAsync()
    {
        foreach (var runner in _runners.Values)
        {
            await runner.DisposeAsync();
        }
        _runners.Clear();
        _writeDispatcher.SetRunners([]);
    }

    private async Task UploadBufferedDataAsync(CancellationToken stoppingToken)
    {
        var maximumSamples = 5000;
        if (_configuration is not null)
        {
            maximumSamples = Math.Max(100, _configuration.Transfer.MaximumSamplesPerUpload);
        }

        // Keep sending while there is a backlog (after an outage), then return to the normal interval.
        var keepSending = true;
        while (keepSending && !stoppingToken.IsCancellationRequested)
        {
            var batch = _buffer.TakeBatch(maximumSamples);
            var commandResults = _commandLedger.TakeUnreportedResults();
            var runReports = _integrator.TakeFinishedRunReports();
            IReadOnlyList<EdgeForwardedAction> forwardedActions = [];
            if (_integrator.IsActive)
            {
                forwardedActions = _integrator.TakeForwardedActions(20);
            }
            var upload = BuildUpload(batch, commandResults, runReports, forwardedActions);

            EdgeUploadResponse response;
            try
            {
                response = await _server.UploadAsync(upload, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _commandLedger.ReturnUnreportedResults(commandResults);
                _integrator.ReturnForwardedActions(forwardedActions);
                throw;
            }
            catch (Exception exception)
            {
                _commandLedger.ReturnUnreportedResults(commandResults);
                _integrator.ReturnForwardedActions(forwardedActions);
                _logger.LogWarning(
                    "Upload failed ({Buffered} values buffered): {Error}",
                    _buffer.Count(),
                    exception.Message);
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, _options.RetryDelaySeconds)), _timeProvider, stoppingToken);
                return;
            }

            if (batch is not null)
            {
                _buffer.Confirm(batch);
            }
            _integrator.ConfirmRunReports(runReports);
            var forwardedResults = response.ForwardedResults ?? [];
            _integrator.ApplyForwardedResults(forwardedResults);
            var answeredRunIds = forwardedResults.Select(result => result.RunId).ToHashSet();
            _integrator.ReturnForwardedActions(
                forwardedActions.Where(action => !answeredRunIds.Contains(action.RunId)).ToList());
            DeliverWriteCommands(response.WriteCommands);
            if (_configuration is not null && response.ConfigurationVersion != _configuration.ConfigurationVersion)
            {
                _configurationRefreshRequested = true;
            }

            keepSending = batch is not null && batch.Samples.Count >= maximumSamples;
        }
    }

    private EdgeUpload BuildUpload(
        BufferedBatch? batch,
        IReadOnlyList<EdgeCommandResult> commandResults,
        IReadOnlyList<EdgeActionRunReport> runReports,
        IReadOnlyList<EdgeForwardedAction> forwardedActions)
    {
        var connectionReports = new List<EdgeConnectionReport>();
        foreach (var runner in _runners.Values)
        {
            connectionReports.Add(runner.Report());
        }

        Guid batchId;
        IReadOnlyList<EdgeSample> samples;
        if (batch is null)
        {
            batchId = Guid.CreateVersion7();
            samples = [];
        }
        else
        {
            batchId = batch.BatchId;
            samples = batch.Samples;
        }

        var configurationVersion = 0;
        if (_configuration is not null)
        {
            configurationVersion = _configuration.ConfigurationVersion;
        }

        return new EdgeUpload(
            batchId,
            _agentVersion,
            Environment.MachineName,
            configurationVersion,
            _buffer.Count(),
            _buffer.DroppedSampleCount,
            _buffer.OldestTimestamp(),
            samples,
            connectionReports,
            commandResults,
            runReports,
            forwardedActions);
    }

    private void DeliverWriteCommands(IReadOnlyList<EdgeWriteCommand> writeCommands)
    {
        foreach (var command in writeCommands)
        {
            if (_runners.TryGetValue(command.ConnectionId, out var runner))
            {
                runner.QueueWrite(command);
                continue;
            }
            if (_commandLedger.TryBegin(command.CommandId, _timeProvider.GetUtcNow()))
            {
                var result = new EdgeCommandResult(
                    command.CommandId,
                    false,
                    "The connection is not running on this gateway.",
                    _timeProvider.GetUtcNow());
                _commandLedger.RecordResult(result);
            }
        }
    }

    private async Task WaitForNextUploadAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(1);
        if (_configuration is not null)
        {
            interval = TimeSpan.FromMilliseconds(Math.Max(100, _configuration.Transfer.UploadIntervalMilliseconds));
        }
        await _uploadSignal.WaitAsync(interval, stoppingToken);
    }

    private EdgeConfigurationDocument? LoadCachedConfiguration()
    {
        if (!File.Exists(_configurationCachePath))
        {
            return null;
        }
        try
        {
            var json = File.ReadAllText(_configurationCachePath);
            return JsonSerializer.Deserialize<EdgeConfigurationDocument>(json, MesServerClient.JsonOptions);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("The cached configuration could not be read: {Error}", exception.Message);
            return null;
        }
    }

    private void SaveCachedConfiguration(EdgeConfigurationDocument configuration)
    {
        try
        {
            var json = JsonSerializer.Serialize(configuration, MesServerClient.JsonOptions);
            var temporaryPath = _configurationCachePath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _configurationCachePath, overwrite: true);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("The configuration could not be cached: {Error}", exception.Message);
        }
    }
}
