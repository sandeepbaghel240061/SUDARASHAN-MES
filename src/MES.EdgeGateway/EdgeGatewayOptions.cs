using MES.EdgeGateway.Integrator;

namespace MES.EdgeGateway;

/// <summary>Settings of the edge gateway (section "EdgeGateway" in appsettings.json or environment variables).</summary>
public sealed class EdgeGatewayOptions
{
    public const string SectionName = "EdgeGateway";

    /// <summary>Base address of the MES API, for example https://mes.example.com/.</summary>
    public string ServerUrl { get; set; } = "";

    /// <summary>
    /// The key issued in the MES ("gateway id.secret"). Keep it out of files: set the environment variable
    /// EdgeGateway__GatewayKey on the gateway computer.
    /// </summary>
    public string GatewayKey { get; set; } = "";

    /// <summary>Folder for the offline buffer (SQLite) and the cached configuration.</summary>
    public string DataDirectory { get; set; } = "edge-data";

    /// <summary>
    /// Allows simulated machines. Only for designated development and test environments; the MES must allow it too.
    /// </summary>
    public bool AllowSimulation { get; set; }

    /// <summary>Upper limit of buffered samples while the MES is unreachable. The oldest samples are dropped first.</summary>
    public long MaximumBufferedSamples { get; set; } = 2_000_000;

    /// <summary>A value that has not changed is still sent this often, so the MES knows it is current.</summary>
    public int RefreshUnchangedValuesSeconds { get; set; } = 300;

    /// <summary>Settings of the Machine Integrator client part (action groups run next to the machines).</summary>
    public EdgeIntegratorSettings Integrator { get; set; } = new();

    public int HttpTimeoutSeconds { get; set; } = 30;

    /// <summary>Wait between retries when the MES cannot be reached.</summary>
    public int RetryDelaySeconds { get; set; } = 10;
}
