using Opc.Ua;
using Opc.Ua.Configuration;

namespace MES.OpcSimulator;

/// <summary>Settings of the simulated OPC UA server.</summary>
public sealed class SimulatedOpcServerOptions
{
    /// <summary>Endpoint the server listens on. 0.0.0.0 listens on all addresses (needed in a container).</summary>
    public string EndpointUrl { get; set; } = "opc.tcp://0.0.0.0:4840/SudarashanSimulator";

    /// <summary>Folder for the server certificate store.</summary>
    public string PkiPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "pki");

    /// <summary>How often the simulated machine moves on.</summary>
    public int TickMilliseconds { get; set; } = 500;

    /// <summary>Start the machine in the Running state (otherwise a client must write StartCommand).</summary>
    public bool StartRunning { get; set; } = true;
}

/// <summary>
/// Starts and stops the simulated OPC UA server and drives the simulation clock. Used by the console program and by
/// the integration tests, which run the server inside the test process.
/// </summary>
public sealed class SimulatedOpcServerHost : IAsyncDisposable
{
    private readonly SimulatedOpcServerOptions _options;
    private ApplicationInstance? _application;
    private CancellationTokenSource? _tickCancellation;
    private Task? _tickTask;

    public SimulatedOpcServerHost(SimulatedOpcServerOptions options, MachineSimulation? simulation = null)
    {
        _options = options;
        Simulation = simulation ?? new MachineSimulation();
    }

    public MachineSimulation Simulation { get; }

    /// <summary>The URL a client connects to (host name of 0.0.0.0 replaced by localhost).</summary>
    public string ClientEndpointUrl => _options.EndpointUrl.Replace("0.0.0.0", "localhost", StringComparison.Ordinal);

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        var applicationUri = $"urn:{System.Net.Dns.GetHostName()}:SUDARASHAN-MES:OpcSimulator";
        var configuration = new ApplicationConfiguration
        {
            ApplicationName = "SUDARASHAN-MES OPC UA Simulator",
            ApplicationUri = applicationUri,
            ProductUri = "urn:sudarashan-mes:opc-simulator",
            ApplicationType = ApplicationType.Server,
            SecurityConfiguration = new SecurityConfiguration
            {
                ApplicationCertificate = new CertificateIdentifier
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(_options.PkiPath, "own"),
                    SubjectName = "CN=SUDARASHAN-MES OPC UA Simulator",
                },
                TrustedIssuerCertificates = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(_options.PkiPath, "issuer"),
                },
                TrustedPeerCertificates = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(_options.PkiPath, "trusted"),
                },
                RejectedCertificateStore = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(_options.PkiPath, "rejected"),
                },
                // A simulator accepts any client certificate; it only offers the unsecured endpoint anyway.
                AutoAcceptUntrustedCertificates = true,
                AddAppCertToTrustedStore = false,
            },
            TransportConfigurations = new TransportConfigurationCollection(),
            TransportQuotas = new TransportQuotas { OperationTimeout = 15_000 },
            ServerConfiguration = new ServerConfiguration
            {
                BaseAddresses = { _options.EndpointUrl },
                SecurityPolicies =
                {
                    new ServerSecurityPolicy
                    {
                        SecurityMode = MessageSecurityMode.None,
                        SecurityPolicyUri = SecurityPolicies.None,
                    },
                },
                UserTokenPolicies = { new UserTokenPolicy(UserTokenType.Anonymous) },
                MinRequestThreadCount = 5,
                MaxRequestThreadCount = 100,
                MaxQueuedRequestCount = 200,
            },
        };
        await configuration.ValidateAsync(ApplicationType.Server, cancellationToken);

        _application = new ApplicationInstance(configuration);
        await _application.CheckApplicationInstanceCertificatesAsync(false, null, cancellationToken);
        await _application.StartAsync(new SimulatorServer(Simulation));

        if (_options.StartRunning)
        {
            Simulation.Write("Commands.StartCommand", true);
        }

        _tickCancellation = new CancellationTokenSource();
        _tickTask = RunSimulationClockAsync(_tickCancellation.Token);
    }

    public async Task StopAsync()
    {
        if (_tickCancellation is not null)
        {
            await _tickCancellation.CancelAsync();
            if (_tickTask is not null)
            {
                await _tickTask;
            }
        }
        _tickCancellation = null;
        _tickTask = null;
        if (_application is not null)
        {
            await _application.StopAsync();
            _application = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private async Task RunSimulationClockAsync(CancellationToken cancellationToken)
    {
        var tickInterval = TimeSpan.FromMilliseconds(_options.TickMilliseconds);
        using var timer = new PeriodicTimer(tickInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                Simulation.Advance(tickInterval);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopping.
        }
    }
}
