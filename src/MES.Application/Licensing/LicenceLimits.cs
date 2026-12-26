namespace MES.Application.Licensing;

/// <summary>The counted limits of a licence.</summary>
public enum LicensedLimit
{
    ActiveUsers = 1,
    Plants = 2,
    Machines = 3,
}

/// <summary>
/// Asked before something that is counted by the licence is added or reactivated. It only ever refuses to add more;
/// it never removes or deactivates what already exists.
/// </summary>
public interface ILicenceLimitGate
{
    Task EnsureCanAddAsync(LicensedLimit limit, CancellationToken cancellationToken = default);

    /// <summary>How many of the counted things exist now (active users, active plants, active machines).</summary>
    Task<int> CountUsedAsync(LicensedLimit limit, CancellationToken cancellationToken = default);
}

/// <summary>Used by hosts that run without licensing (nothing is limited).</summary>
internal sealed class NoLicenceLimitGate : ILicenceLimitGate
{
    public Task EnsureCanAddAsync(LicensedLimit limit, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<int> CountUsedAsync(LicensedLimit limit, CancellationToken cancellationToken = default) => Task.FromResult(0);
}

/// <summary>A request was refused because of the licence (limit reached). Mapped to HTTP 403 with a licence code.</summary>
public sealed class LicenceLimitException(string code, string message) : Common.ApplicationErrorException(message)
{
    public string Code { get; } = code;
}
