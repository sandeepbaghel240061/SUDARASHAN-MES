using MES.Domain.Common;

namespace MES.Domain.Integration;

/// <summary>
/// A connection to one external system (ERP, PLM and so on). The connection never stores a password or key: it
/// stores the NAME of a secret (<see cref="SecretName"/>) which the host resolves from its configuration or from
/// environment variables ("Integration:Secrets:{name}").
/// </summary>
public class IntegrationConnection : TenantEntity
{
    private IntegrationConnection() { }

    public IntegrationConnection(
        string code,
        string name,
        IntegrationSystemType systemType,
        string? description,
        string? baseUrl,
        IntegrationAuthMode authMode,
        string? authHeaderName,
        string? secretName,
        int timeoutSeconds)
    {
        Code = Guard.Code(code, "Connection code");
        Update(name, systemType, description, baseUrl, authMode, authHeaderName, secretName, timeoutSeconds);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public IntegrationSystemType SystemType { get; private set; }
    public string? Description { get; private set; }

    /// <summary>Address of the external system for outbound calls. Empty when the system only sends to the MES.</summary>
    public string? BaseUrl { get; private set; }

    public IntegrationAuthMode AuthMode { get; private set; }
    public string? AuthHeaderName { get; private set; }

    /// <summary>Name of the secret (never the secret itself). Also used to sign outbound bodies (HMAC-SHA256).</summary>
    public string? SecretName { get; private set; }

    public int TimeoutSeconds { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset? LastTestedAtUtc { get; private set; }
    public bool? LastTestSucceeded { get; private set; }
    public string? LastTestMessage { get; private set; }

    public void Update(
        string name,
        IntegrationSystemType systemType,
        string? description,
        string? baseUrl,
        IntegrationAuthMode authMode,
        string? authHeaderName,
        string? secretName,
        int timeoutSeconds)
    {
        Name = Guard.Required(name, "Name");
        SystemType = systemType;
        Description = Guard.Optional(description, "Description");
        BaseUrl = NormalizeBaseUrl(baseUrl);
        AuthMode = authMode;
        AuthHeaderName = Guard.Optional(authHeaderName, "Header name", 100);
        SecretName = Guard.Optional(secretName, "Secret name", 100);
        if (timeoutSeconds is < 1 or > 300)
        {
            throw new DomainException("The timeout must be between 1 and 300 seconds.");
        }
        TimeoutSeconds = timeoutSeconds;

        if (authMode != IntegrationAuthMode.None && SecretName is null)
        {
            throw new DomainException("Name the secret that holds the credential for this authentication mode.");
        }
        if (authMode == IntegrationAuthMode.ApiKeyHeader && AuthHeaderName is null)
        {
            throw new DomainException("Name the header that carries the API key.");
        }
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void RecordTest(bool succeeded, string message, DateTimeOffset now)
    {
        LastTestedAtUtc = now;
        LastTestSucceeded = succeeded;
        LastTestMessage = Guard.Optional(message, "Message", 500);
    }

    private static string? NormalizeBaseUrl(string? baseUrl)
    {
        var trimmed = Guard.Optional(baseUrl, "Base URL", 500);
        if (trimmed is null)
        {
            return null;
        }
        var isAbsolute = Uri.TryCreate(trimmed, UriKind.Absolute, out var parsed);
        if (!isAbsolute || parsed is null || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException("The base URL must be a full http:// or https:// address.");
        }
        if (!string.IsNullOrEmpty(parsed.UserInfo))
        {
            throw new DomainException("Do not put a user name or password in the URL; use a secret instead.");
        }
        return trimmed.TrimEnd('/');
    }
}
