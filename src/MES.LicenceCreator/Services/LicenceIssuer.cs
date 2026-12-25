using System.Security.Cryptography;
using System.Text.Json;
using MES.Licensing;

namespace MES.LicenceCreator.Services;

/// <summary>What is entered on the New licence screen.</summary>
public sealed class LicenceIssueRequest
{
    public string CustomerId { get; set; } = "";
    public LicenceType Type { get; set; } = LicenceType.Production;
    public DateOnly ValidFrom { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    /// <summary>Null means the licence does not expire.</summary>
    public DateOnly? ValidUntil { get; set; }
    public int GraceDays { get; set; } = 30;
    public List<string> Features { get; set; } = [];
    public int? MaxActiveUsers { get; set; }
    public int? MaxPlants { get; set; }
    public int? MaxMachines { get; set; }
    public string InstallationId { get; set; } = "";
    public string Notes { get; set; } = "";
}

/// <summary>One line of the register of issued licences.</summary>
public sealed record IssuedLicenceRecord(
    string LicenceId,
    string CustomerId,
    string CustomerName,
    LicenceType Type,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset? ValidUntilUtc,
    IReadOnlyList<string> Features,
    string InstallationId,
    string FileName);

public sealed record LicenceIssueResult(bool Succeeded, string Message, IssuedLicenceRecord? Record, string FileText);

/// <summary>Signs licences with the private key of the authority and keeps the register of what was issued.</summary>
public sealed class LicenceIssuer(
    CreatorStorage storage,
    AuthorityKeyService authority,
    CustomerRegistry customers,
    TimeProvider timeProvider)
{
    private readonly object _lock = new();

    public LicenceIssueResult Issue(LicenceIssueRequest request, string passphrase)
    {
        var customer = customers.Find(request.CustomerId);
        if (customer is null)
        {
            return Failed("Choose a customer.");
        }
        if (request.Features.Count == 0)
        {
            return Failed("Choose at least one module. A licence without modules would only allow the core functions.");
        }
        if (request.ValidUntil is { } until && until < request.ValidFrom)
        {
            return Failed("The end date is before the start date.");
        }
        if (request.GraceDays is < 0 or > 365)
        {
            return Failed("The grace period must be between 0 and 365 days.");
        }
        if (request.MaxActiveUsers is <= 0 || request.MaxPlants is <= 0 || request.MaxMachines is <= 0)
        {
            return Failed("A limit must be a positive number, or empty for unlimited.");
        }
        var unknownFeatures = request.Features.Where(code => LicenceFeatures.Find(code) is null).ToList();
        if (unknownFeatures.Count > 0)
        {
            return Failed("Unknown module: " + string.Join(", ", unknownFeatures));
        }

        using var signingKey = authority.Unlock(passphrase);
        if (signingKey is null)
        {
            return Failed(authority.HasKeyPair
                ? "The passphrase is wrong."
                : "There is no key pair yet. Create the authority key pair first.");
        }

        var now = timeProvider.GetUtcNow();
        var licenceId = $"LIC-{now:yyyyMMdd}-{RandomNumberGenerator.GetHexString(6)}";
        var payload = new LicencePayload
        {
            LicenceId = licenceId,
            Type = request.Type,
            Customer = customer,
            IssuedAtUtc = now,
            ValidFromUtc = new DateTimeOffset(request.ValidFrom.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            ValidUntilUtc = request.ValidUntil is { } endDate
                ? new DateTimeOffset(endDate.ToDateTime(new TimeOnly(23, 59, 59)), TimeSpan.Zero)
                : null,
            GraceDays = request.GraceDays,
            Features = request.Features.Select(code => LicenceFeatures.Find(code)!.Code).Distinct().Order().ToList(),
            Limits = new LicenceLimits
            {
                MaxActiveUsers = request.MaxActiveUsers,
                MaxPlants = request.MaxPlants,
                MaxMachines = request.MaxMachines,
            },
            InstallationId = string.IsNullOrWhiteSpace(request.InstallationId) ? null : request.InstallationId.Trim(),
            Notes = request.Notes.Trim(),
        };

        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, LicenceJson.Options);
        var signature = signingKey.SignData(payloadBytes, HashAlgorithmName.SHA256);
        var envelope = new LicenceEnvelope
        {
            Payload = Convert.ToBase64String(payloadBytes),
            Signature = Convert.ToBase64String(signature),
            AuthorityFingerprint = authority.Fingerprint,
        };
        var fileText = JsonSerializer.Serialize(envelope, LicenceJson.Options);

        // The file must verify with the public key before it leaves the building.
        var check = LicenceVerifier.Verify(fileText, authority.PublicKeyPem);
        if (!check.IsValid)
        {
            return Failed("The new licence did not verify against the public key: " + check.Message);
        }

        var fileName = $"{licenceId}-{SafeFilePart(customer.CustomerId)}.meslicence";
        var record = new IssuedLicenceRecord(
            licenceId, customer.CustomerId, customer.Name, payload.Type, now, payload.ValidFromUtc, payload.ValidUntilUtc,
            payload.Features, payload.InstallationId ?? "", fileName);
        lock (_lock)
        {
            Directory.CreateDirectory(storage.IssuedDirectory);
            File.WriteAllText(Path.Combine(storage.IssuedDirectory, fileName), fileText);
            var register = ReadRegister();
            register.Add(record);
            File.WriteAllText(storage.IssuedRegisterPath, JsonSerializer.Serialize(register, LicenceJson.Options));
        }
        return new LicenceIssueResult(true, $"Licence {licenceId} issued to {customer.Name}.", record, fileText);
    }

    public IReadOnlyList<IssuedLicenceRecord> Register()
    {
        lock (_lock)
        {
            return ReadRegister().OrderByDescending(record => record.IssuedAtUtc).ToList();
        }
    }

    public string? ReadFile(string licenceId)
    {
        var record = Register().FirstOrDefault(entry => string.Equals(entry.LicenceId, licenceId, StringComparison.OrdinalIgnoreCase));
        if (record is null)
        {
            return null;
        }
        var path = Path.Combine(storage.IssuedDirectory, Path.GetFileName(record.FileName));
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    private List<IssuedLicenceRecord> ReadRegister()
    {
        if (!File.Exists(storage.IssuedRegisterPath))
        {
            return [];
        }
        return JsonSerializer.Deserialize<List<IssuedLicenceRecord>>(File.ReadAllText(storage.IssuedRegisterPath), LicenceJson.Options) ?? [];
    }

    private static LicenceIssueResult Failed(string message) => new(false, message, null, "");

    private static string SafeFilePart(string value)
    {
        return new string(value.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_').ToArray());
    }
}
