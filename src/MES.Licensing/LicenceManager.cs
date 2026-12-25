using System.Security.Cryptography;

namespace MES.Licensing;

public sealed record LicenceInstallResult(bool Succeeded, string Message, LicenceStatus? Status);

/// <summary>One licence that was loaded before, kept for the record. Nothing is ever deleted.</summary>
public sealed record InstalledLicenceRecord(string FileName, DateTimeOffset SavedUtc, string CustomerName, string LicenceId, DateTimeOffset? ValidUntilUtc);

/// <summary>Loads licences and the trusted authority key into the shared configuration directory (used by the Configuration Manager).</summary>
public sealed class LicenceManager(LicenceLocations locations, FileLicenceProvider provider, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public LicenceLocations Locations => locations;
    public LicenceStatus Status => provider.Current;

    public string AuthorityKey(out bool isBuiltIn) => FileLicenceProvider.ReadAuthorityKey(locations, out isBuiltIn);

    public string InstallationId => FileLicenceProvider.ReadOrCreateInstallationId(locations);

    /// <summary>
    /// Sets the public key of the licence authority. Allowed once: when a key is set (or built into the program) it
    /// cannot be replaced from here, so that nobody can swap in their own authority. To change it, an administrator
    /// removes the file authority-public-key.pem from the licence folder on the server.
    /// </summary>
    public LicenceInstallResult InstallAuthority(string publicKeyPem)
    {
        if (!string.IsNullOrEmpty(AuthorityKey(out var isBuiltIn)))
        {
            return new LicenceInstallResult(false,
                isBuiltIn
                    ? "This program has the licence authority built in; it cannot be changed."
                    : "A licence authority is already trusted. To replace it, remove the file authority-public-key.pem from the licence folder on the server.",
                null);
        }
        try
        {
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKeyPem);
            if (key.KeySize != 256)
            {
                return new LicenceInstallResult(false, "The key must be an ECDSA P-256 public key.", null);
            }
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            return new LicenceInstallResult(false, "This is not a public key in PEM format (it must start with BEGIN PUBLIC KEY).", null);
        }
        Directory.CreateDirectory(locations.Directory);
        File.WriteAllText(locations.AuthorityKeyPath, publicKeyPem.Trim() + Environment.NewLine);
        var status = provider.Reload();
        return new LicenceInstallResult(true, "The licence authority is trusted now. Its fingerprint is " + status.AuthorityFingerprint + ".", status);
    }

    /// <summary>Checks a licence file and, if it is good, makes it the current licence. The old one is kept in the history.</summary>
    public LicenceInstallResult InstallLicence(string licenceFileText)
    {
        var authorityKey = AuthorityKey(out _);
        if (authorityKey.Length == 0)
        {
            return new LicenceInstallResult(false, "No licence authority is trusted yet. Set the trusted licence authority first (the public key you received from the licence creator).", null);
        }
        var verification = LicenceVerifier.Verify(licenceFileText, authorityKey);
        if (!verification.IsValid || verification.Payload is null)
        {
            return new LicenceInstallResult(false, verification.Message, null);
        }

        // Would this licence be used on this installation? Check before replacing a working one.
        var installationId = InstallationId;
        var probe = LicenceEvaluator.Evaluate(new LicenceEvaluationInput
        {
            NowUtc = _timeProvider.GetUtcNow(),
            HasLicenceFile = true,
            Verification = verification,
            InstallationId = installationId,
            TrialStartedUtc = _timeProvider.GetUtcNow(),
            IsDevelopmentEnvironment = false,
            AuthorityFingerprint = LicenceVerifier.Fingerprint(authorityKey),
        });
        if (probe.LicenceProblem.Length > 0)
        {
            return new LicenceInstallResult(false, probe.LicenceProblem, null);
        }

        Directory.CreateDirectory(locations.Directory);
        Directory.CreateDirectory(locations.HistoryDirectory);
        var now = _timeProvider.GetUtcNow();
        var historyName = $"{now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}-{SafeName(verification.Payload.LicenceId)}.meslicence";
        File.WriteAllText(Path.Combine(locations.HistoryDirectory, historyName), licenceFileText);
        var temporaryPath = locations.LicenceFilePath + ".new";
        File.WriteAllText(temporaryPath, licenceFileText);
        File.Move(temporaryPath, locations.LicenceFilePath, overwrite: true);

        var status = provider.Reload();
        return new LicenceInstallResult(true, status.Message, status);
    }

    /// <summary>The licences that were loaded before, newest first.</summary>
    public IReadOnlyList<InstalledLicenceRecord> History()
    {
        if (!Directory.Exists(locations.HistoryDirectory))
        {
            return [];
        }
        var authorityKey = AuthorityKey(out _);
        var records = new List<InstalledLicenceRecord>();
        foreach (var path in Directory.EnumerateFiles(locations.HistoryDirectory, "*.meslicence"))
        {
            var verification = authorityKey.Length == 0 ? null : LicenceVerifier.Verify(File.ReadAllText(path), authorityKey);
            records.Add(new InstalledLicenceRecord(
                Path.GetFileName(path),
                File.GetLastWriteTimeUtc(path),
                verification?.Payload?.Customer.Name ?? "(cannot be checked)",
                verification?.Payload?.LicenceId ?? "",
                verification?.Payload?.ValidUntilUtc));
        }
        return records.OrderByDescending(record => record.SavedUtc).ToList();
    }

    private static string SafeName(string value)
    {
        var characters = value.Where(character => char.IsLetterOrDigit(character) || character is '-' or '_').ToArray();
        return characters.Length == 0 ? "licence" : new string(characters);
    }
}
