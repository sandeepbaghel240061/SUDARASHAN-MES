using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MES.Licensing;

namespace MES.UnitTests.Licensing;

/// <summary>Makes licences the way the Licence Creator does, with a throw-away key pair, for the tests.</summary>
internal sealed class TestAuthority : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public string PublicKeyPem => _key.ExportSubjectPublicKeyInfoPem();

    public string Sign(LicencePayload payload)
    {
        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, LicenceJson.Options);
        var envelope = new LicenceEnvelope
        {
            Payload = Convert.ToBase64String(payloadBytes),
            Signature = Convert.ToBase64String(_key.SignData(payloadBytes, HashAlgorithmName.SHA256)),
        };
        return JsonSerializer.Serialize(envelope, LicenceJson.Options);
    }

    public static LicencePayload Payload(
        DateTimeOffset validFrom,
        DateTimeOffset? validUntil,
        int graceDays = 30,
        string[]? features = null,
        string? installationId = null)
    {
        return new LicencePayload
        {
            LicenceId = "LIC-TEST-1",
            Customer = new LicenceCustomer { CustomerId = "ACME", Name = "Acme Works" },
            IssuedAtUtc = validFrom,
            ValidFromUtc = validFrom,
            ValidUntilUtc = validUntil,
            GraceDays = graceDays,
            Features = (features ?? [LicenceFeatures.Production, LicenceFeatures.Quality]).ToList(),
            Limits = new LicenceLimits { MaxActiveUsers = 10, MaxPlants = 2, MaxMachines = 5 },
            InstallationId = installationId,
        };
    }

    public void Dispose() => _key.Dispose();
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal static class TempDirectory
{
    public static string Create()
    {
        var path = Path.Combine(Path.GetTempPath(), "mes-licence-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(path);
        return path;
    }
}
