using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>
/// A service the Global Process Manager keeps in touch with: an MES API instance, the portal, the Process Builder,
/// the edge gateway, an integration service or the API of another site. The hub checks its health, records its
/// version and the builds it holds, and (for services that accept packages) pushes packages to it.
/// </summary>
public class ManagedService : TenantEntity
{
    private ManagedService() { }

    public ManagedService(
        string code,
        string name,
        ServiceKind kind,
        string baseAddress,
        string? healthPath,
        Guid? environmentId,
        string? secretName,
        bool acceptsPackages)
    {
        Code = Guard.Code(code, "Service code");
        IsActive = true;
        Health = ServiceHealth.Unknown;
        Change(name, kind, baseAddress, healthPath, environmentId, secretName, acceptsPackages);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public ServiceKind Kind { get; private set; }
    /// <summary>Base address of the service, for example http://localhost:5102.</summary>
    public string BaseAddress { get; private set; } = default!;
    /// <summary>Path that answers 200 while the service is alive. Defaults to /health.</summary>
    public string HealthPath { get; private set; } = "/health";
    /// <summary>The environment (site or stage) this service belongs to. Empty means this installation.</summary>
    public Guid? EnvironmentId { get; private set; }
    /// <summary>Name of the secret (Deployment:Secrets) with the token the service accepts. The value is never stored here.</summary>
    public string? SecretName { get; private set; }
    /// <summary>True for MES API instances: the hub can send them packages and read the builds they hold.</summary>
    public bool AcceptsPackages { get; private set; }
    public bool IsActive { get; private set; }

    public ServiceHealth Health { get; private set; }
    public string? Version { get; private set; }
    public DateTimeOffset? LastCheckedAtUtc { get; private set; }
    public DateTimeOffset? LastHealthyAtUtc { get; private set; }
    /// <summary>Last time the service itself reported in (heartbeat call) or the hub read its builds.</summary>
    public DateTimeOffset? LastReportAtUtc { get; private set; }
    public int ConsecutiveFailures { get; private set; }
    public string? LastError { get; private set; }
    /// <summary>The builds the service says it holds, as "PROJECT=build" lines. Empty until it reported.</summary>
    public string? ReportedBuilds { get; private set; }
    public bool HasReportedBuilds { get; private set; }
    public DateTimeOffset? LastPushAtUtc { get; private set; }
    public string? LastPushResult { get; private set; }

    public void Change(
        string name,
        ServiceKind kind,
        string baseAddress,
        string? healthPath,
        Guid? environmentId,
        string? secretName,
        bool acceptsPackages)
    {
        Name = Guard.Required(name, "Name", 200);
        Kind = kind;
        BaseAddress = Guard.Required(baseAddress, "Address", 500).TrimEnd('/');
        var addressIsValid = Uri.TryCreate(BaseAddress, UriKind.Absolute, out var parsedAddress)
            && (parsedAddress.Scheme == Uri.UriSchemeHttp || parsedAddress.Scheme == Uri.UriSchemeHttps);
        if (!addressIsValid)
        {
            throw new DomainException("The address must be a full web address such as http://localhost:5102.");
        }
        var path = string.IsNullOrWhiteSpace(healthPath) ? "/health" : healthPath.Trim();
        HealthPath = path.StartsWith('/') ? path : "/" + path;
        EnvironmentId = environmentId;
        SecretName = Guard.Optional(secretName, "Secret name", 100);
        AcceptsPackages = acceptsPackages;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        if (!isActive)
        {
            Health = ServiceHealth.Unknown;
        }
    }

    /// <summary>Records the result of a health check.</summary>
    public void NoteHealthCheck(bool isAlive, string? version, string? error, DateTimeOffset now, int failuresBeforeDown)
    {
        LastCheckedAtUtc = now;
        if (isAlive)
        {
            Health = ServiceHealth.Healthy;
            LastHealthyAtUtc = now;
            ConsecutiveFailures = 0;
            LastError = null;
            if (!string.IsNullOrWhiteSpace(version))
            {
                Version = Guard.Optional(version, "Version", 100);
            }
            return;
        }
        ConsecutiveFailures++;
        LastError = Guard.Optional(error, "Error", 500);
        Health = ConsecutiveFailures >= Math.Max(1, failuresBeforeDown) ? ServiceHealth.Down : ServiceHealth.Degraded;
    }

    /// <summary>Records what the service says it holds (its own heartbeat, or the hub reading it).</summary>
    public void NoteReport(string? version, IReadOnlyDictionary<string, int>? builds, DateTimeOffset now)
    {
        LastReportAtUtc = now;
        if (!string.IsNullOrWhiteSpace(version))
        {
            Version = Guard.Optional(version, "Version", 100);
        }
        if (builds is not null)
        {
            ReportedBuilds = string.Join('\n', builds.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key}={entry.Value}"));
            HasReportedBuilds = true;
        }
    }

    public void NotePush(string result, DateTimeOffset now)
    {
        LastPushAtUtc = now;
        LastPushResult = Guard.Optional(result, "Result", 500);
    }

    public IReadOnlyDictionary<string, int> ReportedBuildMap()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in (ReportedBuilds ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf('=');
            if (separator > 0 && int.TryParse(line[(separator + 1)..], out var buildNumber))
            {
                map[line[..separator]] = buildNumber;
            }
        }
        return map;
    }
}

/// <summary>One thing the hub did with a service or noticed about it: a push, a change of health, a drift.</summary>
public class ServiceEvent : TenantEntity
{
    private ServiceEvent() { }

    public ServiceEvent(Guid serviceId, string kind, bool isSuccess, string message, DateTimeOffset now)
    {
        ServiceId = serviceId;
        Kind = Guard.Required(kind, "Kind", 30);
        IsSuccess = isSuccess;
        Message = Guard.Required(message, "Message", 500);
        OccurredAtUtc = now;
    }

    public Guid ServiceId { get; private set; }
    /// <summary>Push, Health, Drift or Heartbeat.</summary>
    public string Kind { get; private set; } = default!;
    public bool IsSuccess { get; private set; }
    public string Message { get; private set; } = default!;
    public DateTimeOffset OccurredAtUtc { get; private set; }
}
