using System.Text.Json;
using System.Text.Json.Serialization;

namespace MES.Licensing;

public enum LicenceType
{
    /// <summary>A paid licence for production use.</summary>
    Production = 1,
    /// <summary>A time limited licence for evaluation by a customer.</summary>
    Evaluation = 2,
    /// <summary>A licence for development and testing; the application shows that it is not for production.</summary>
    Development = 3,
}

/// <summary>Who the licence was issued to.</summary>
public sealed class LicenceCustomer
{
    public string CustomerId { get; set; } = "";
    public string Name { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string ContactEmail { get; set; } = "";
}

/// <summary>
/// The limits of a licence. A limit that is not set (null) is unlimited. Counts are checked when something is added,
/// never by removing data that already exists.
/// </summary>
public sealed class LicenceLimits
{
    public int? MaxActiveUsers { get; set; }
    public int? MaxPlants { get; set; }
    public int? MaxMachines { get; set; }
}

/// <summary>The signed content of a licence.</summary>
public sealed class LicencePayload
{
    public string LicenceId { get; set; } = "";
    public LicenceType Type { get; set; } = LicenceType.Production;
    public LicenceCustomer Customer { get; set; } = new();
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ValidFromUtc { get; set; }
    /// <summary>The last moment of the licence. Null means the licence does not expire.</summary>
    public DateTimeOffset? ValidUntilUtc { get; set; }
    /// <summary>Days after the end date during which everything still works while a warning is shown.</summary>
    public int GraceDays { get; set; } = 30;
    /// <summary>Codes of the licensed modules (see <see cref="LicenceFeatures"/>). Core features need no entry.</summary>
    public List<string> Features { get; set; } = [];
    public LicenceLimits Limits { get; set; } = new();
    /// <summary>When set, the licence works only on the installation with this id (shown in the Configuration Manager).</summary>
    public string? InstallationId { get; set; }
    public string Notes { get; set; } = "";
}

/// <summary>The file that is sent to the customer: the signed payload and the signature.</summary>
public sealed class LicenceEnvelope
{
    public const string CurrentFormat = "sudarashan-mes-licence-1";

    public string Format { get; set; } = CurrentFormat;
    /// <summary>The payload as JSON text, encoded in Base64. The signature covers exactly these bytes.</summary>
    public string Payload { get; set; } = "";
    /// <summary>ECDSA P-256 signature (SHA-256) over the payload bytes, Base64.</summary>
    public string Signature { get; set; } = "";
    /// <summary>Fingerprint of the public key that verifies the signature.</summary>
    public string AuthorityFingerprint { get; set; } = "";
}

public static class LicenceJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };
}
