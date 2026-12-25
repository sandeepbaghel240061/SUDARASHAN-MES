using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;

namespace MES.Licensing;

/// <summary>Where the licence files live: a folder "licence" inside the shared configuration directory of the MES.</summary>
public sealed class LicenceLocations(string configurationRootDirectory)
{
    public string Directory { get; } = Path.Combine(configurationRootDirectory, "licence");
    public string LicenceFilePath => Path.Combine(Directory, "current.meslicence");
    public string AuthorityKeyPath => Path.Combine(Directory, "authority-public-key.pem");
    public string InstallationIdPath => Path.Combine(Directory, "installation-id.txt");
    public string TrialStartPath => Path.Combine(Directory, "trial-started.txt");
    public string HistoryDirectory => Path.Combine(Directory, "history");
}

public interface ILicenceProvider
{
    /// <summary>The current licence status. Cheap to call; the files are read again every few seconds, so a licence loaded in the Configuration Manager takes effect without a restart.</summary>
    LicenceStatus Current { get; }

    /// <summary>Reads the files again now.</summary>
    LicenceStatus Reload();
}

/// <summary>Reads the licence from the files in the shared configuration directory.</summary>
public sealed class FileLicenceProvider : ILicenceProvider
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(15);
    private const string BuiltInAuthorityResource = "Authority.licence-authority.pem";

    private readonly LicenceLocations _locations;
    private readonly TimeProvider _timeProvider;
    private readonly bool _isDevelopmentEnvironment;
    private readonly object _lock = new();
    private LicenceStatus? _cached;
    private DateTimeOffset _cachedAt;

    public FileLicenceProvider(LicenceLocations locations, bool isDevelopmentEnvironment, TimeProvider? timeProvider = null)
    {
        _locations = locations;
        _isDevelopmentEnvironment = isDevelopmentEnvironment;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public LicenceStatus Current
    {
        get
        {
            lock (_lock)
            {
                var now = _timeProvider.GetUtcNow();
                if (_cached is null || now - _cachedAt >= RefreshInterval)
                {
                    _cached = Compute(now);
                    _cachedAt = now;
                }
                return _cached;
            }
        }
    }

    public LicenceStatus Reload()
    {
        lock (_lock)
        {
            var now = _timeProvider.GetUtcNow();
            _cached = Compute(now);
            _cachedAt = now;
            return _cached;
        }
    }

    /// <summary>The public key that licences must be signed with: built into the program, or placed on the server. Empty if there is none yet.</summary>
    public static string ReadAuthorityKey(LicenceLocations locations, out bool isBuiltIn)
    {
        using var resource = typeof(FileLicenceProvider).Assembly.GetManifestResourceStream(BuiltInAuthorityResource);
        if (resource is not null)
        {
            using var reader = new StreamReader(resource);
            var builtInKey = reader.ReadToEnd();
            if (!string.IsNullOrWhiteSpace(builtInKey))
            {
                isBuiltIn = true;
                return builtInKey;
            }
        }
        isBuiltIn = false;
        return File.Exists(locations.AuthorityKeyPath) ? File.ReadAllText(locations.AuthorityKeyPath) : "";
    }

    /// <summary>The id of this installation. Created on first use and then kept, so that a licence can be tied to it.</summary>
    public static string ReadOrCreateInstallationId(LicenceLocations locations)
    {
        if (File.Exists(locations.InstallationIdPath))
        {
            var existing = File.ReadAllText(locations.InstallationIdPath).Trim();
            if (existing.Length > 0)
            {
                return existing;
            }
        }
        Directory.CreateDirectory(locations.Directory);
        var created = "MES-" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        try
        {
            using var stream = new FileStream(locations.InstallationIdPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream);
            writer.Write(created);
        }
        catch (IOException)
        {
            // Another service created it at the same moment: use that one.
            return File.ReadAllText(locations.InstallationIdPath).Trim();
        }
        return created;
    }

    private DateTimeOffset ReadOrCreateTrialStart(DateTimeOffset now)
    {
        if (File.Exists(_locations.TrialStartPath)
            && DateTimeOffset.TryParse(File.ReadAllText(_locations.TrialStartPath).Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var existing))
        {
            return existing;
        }
        Directory.CreateDirectory(_locations.Directory);
        try
        {
            using var stream = new FileStream(_locations.TrialStartPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream);
            writer.Write(now.ToString("O", CultureInfo.InvariantCulture));
            return now;
        }
        catch (IOException)
        {
            return DateTimeOffset.TryParse(File.ReadAllText(_locations.TrialStartPath).Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var other) ? other : now;
        }
    }

    private LicenceStatus Compute(DateTimeOffset now)
    {
        string installationId;
        DateTimeOffset trialStart;
        try
        {
            installationId = ReadOrCreateInstallationId(_locations);
            trialStart = ReadOrCreateTrialStart(now);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The licence folder cannot be written. Never lock people out because of that: behave like a fresh trial.
            installationId = "unknown";
            trialStart = now;
        }

        var authorityKey = "";
        try
        {
            authorityKey = ReadAuthorityKey(_locations, out _);
        }
        catch (IOException)
        {
            // Treated like "no authority key".
        }
        var authorityFingerprint = "";
        if (authorityKey.Length > 0)
        {
            try
            {
                authorityFingerprint = LicenceVerifier.Fingerprint(authorityKey);
            }
            catch (Exception exception) when (exception is CryptographicException or ArgumentException)
            {
                authorityKey = "";
            }
        }

        var hasLicenceFile = File.Exists(_locations.LicenceFilePath);
        LicenceVerification? verification = null;
        var uncheckableReason = "";
        if (hasLicenceFile)
        {
            if (authorityKey.Length == 0)
            {
                uncheckableReason = "This installation does not yet trust a licence authority, so the licence cannot be checked. Set the trusted licence authority in the Configuration Manager (Licence page).";
            }
            else
            {
                try
                {
                    verification = LicenceVerifier.Verify(File.ReadAllText(_locations.LicenceFilePath), authorityKey);
                }
                catch (IOException exception)
                {
                    uncheckableReason = "The licence file cannot be read: " + exception.Message;
                }
            }
        }

        return LicenceEvaluator.Evaluate(new LicenceEvaluationInput
        {
            NowUtc = now,
            HasLicenceFile = hasLicenceFile,
            Verification = verification,
            UncheckableReason = uncheckableReason,
            InstallationId = installationId,
            TrialStartedUtc = trialStart,
            IsDevelopmentEnvironment = _isDevelopmentEnvironment,
            AuthorityFingerprint = authorityFingerprint,
        });
    }
}
