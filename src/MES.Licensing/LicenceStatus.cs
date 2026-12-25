namespace MES.Licensing;

/// <summary>What the installation is allowed to do right now.</summary>
public enum LicenceMode
{
    /// <summary>Everything the licence includes works.</summary>
    Full = 1,
    /// <summary>The licence has ended but the grace period runs: everything works, with a warning.</summary>
    Grace = 2,
    /// <summary>The licence has ended: data can be read, exported and reported, but not changed. Nothing is deleted or hidden.</summary>
    ReadOnly = 3,
}

public enum LicenceState
{
    Licensed = 1,
    LicensedExpiresSoon = 2,
    Grace = 3,
    Expired = 4,
    Trial = 5,
    TrialExpired = 6,
    Development = 7,
}

/// <summary>The result of looking at the licence: state, what is allowed and a message a person can read.</summary>
public sealed class LicenceStatus
{
    public LicenceState State { get; init; }
    public LicenceMode Mode { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    /// <summary>Why the licence file on the server was not used (damaged, wrong authority, wrong installation...). Empty if it was used or absent.</summary>
    public string LicenceProblem { get; init; } = "";
    public string CustomerName { get; init; } = "";
    public string LicenceId { get; init; } = "";
    public LicenceType? LicenceType { get; init; }
    public DateTimeOffset? ValidFromUtc { get; init; }
    public DateTimeOffset? ValidUntilUtc { get; init; }
    public int? DaysLeft { get; init; }
    public IReadOnlySet<string> Features { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public LicenceLimits Limits { get; init; } = new();
    public string InstallationId { get; init; } = "";
    public string AuthorityFingerprint { get; init; } = "";
    public bool HasLicenceFile { get; init; }
    public DateTimeOffset EvaluatedAtUtc { get; init; }

    public bool IsLicensedFor(LicenceFeature feature)
    {
        return feature.IsCore || Features.Contains(feature.Code);
    }

    /// <summary>True when a warning should be shown to users (ending soon, grace period, read only, trial, development).</summary>
    public bool NeedsAttention => State != LicenceState.Licensed;
}
