namespace MES.Application.Abstractions;

/// <summary>
/// Asks the signed-in user to prove their identity again, for example before an electronic signature. A wrong
/// password counts as a failed sign-in attempt, so signing cannot be used to guess passwords.
/// </summary>
public interface IPasswordVerifier
{
    /// <summary>True when the password belongs to the current user and the account is active and not locked.</summary>
    Task<bool> VerifyCurrentUserAsync(string? password, CancellationToken cancellationToken = default);
}
