namespace MES.Analytics;

/// <summary>Settings of analytics (configuration section "Analytics").</summary>
public sealed class AnalyticsOptions
{
    public const string Section = "Analytics";

    public PythonServiceOptions PythonService { get; set; } = new();
}

/// <summary>The optional Python analytics service. Keep the key in user secrets or the environment.</summary>
public sealed class PythonServiceOptions
{
    public bool Enabled { get; set; }

    /// <summary>Address of the service, for example http://localhost:5200 or http://analytics:5200 inside docker-compose.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Sent as header X-Api-Key. The service refuses calls without it when it was started with a key.</summary>
    public string? ApiKey { get; set; }

    public int TimeoutSeconds { get; set; } = 15;
}
