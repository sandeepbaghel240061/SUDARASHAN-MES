namespace MES.Deployment;

/// <summary>Settings of the Global Process Manager (section "Deployment" of the configuration).</summary>
public sealed class DeploymentSettings
{
    public const string Section = "Deployment";

    /// <summary>The code of this installation's own environment, used as the source site of packages made here.</summary>
    public string SiteCode { get; set; } = "MAIN";

    /// <summary>Name shown for this installation's environment.</summary>
    public string SiteName { get; set; } = "This system";

    /// <summary>Secrets for other installations, by secret name: the sign-in token the other installation accepts.</summary>
    public Dictionary<string, string> Secrets { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Run scheduled deployments and tell the primary site in this host.</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 30;

    /// <summary>How often the hub checks the health of each registered service, in seconds.</summary>
    public int ServiceCheckIntervalSeconds { get; set; } = 60;

    /// <summary>A service that failed this many checks in a row counts as down (fewer failures count as degraded).</summary>
    public int ServiceFailuresBeforeDown { get; set; } = 2;

    /// <summary>Deployment notifications that could not be delivered are dropped after this many days.</summary>
    public int NotificationRetentionDays { get; set; } = 6;

    /// <summary>The largest package file that is accepted, in megabytes.</summary>
    public int MaximumPackageMegabytes { get; set; } = 20;
}
