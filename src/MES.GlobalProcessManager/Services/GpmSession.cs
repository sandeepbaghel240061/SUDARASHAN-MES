using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace MES.GlobalProcessManager.Services;

/// <summary>
/// Who is signed in to the Global Process Manager and the access token used for the MES API. The tokens are also kept,
/// encrypted, in the browser tab's session storage so a page reload does not sign the user out.
/// </summary>
public sealed class GpmSession(ProtectedSessionStorage browserStorage)
{
    private const string StorageKey = "mes-global-process-manager-session";

    public string? AccessToken { get; private set; }

    public string? RefreshToken { get; private set; }

    public DateTimeOffset AccessTokenExpiresAtUtc { get; private set; }

    public string? UserName { get; private set; }

    public bool IsSignedIn => !string.IsNullOrEmpty(AccessToken);

    public event Action? Changed;

    public async Task SignInAsync(string userName, string accessToken, string refreshToken, DateTimeOffset accessTokenExpiresAtUtc)
    {
        UserName = userName;
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        await SaveAsync();
        Changed?.Invoke();
    }

    public async Task UpdateTokensAsync(string accessToken, string refreshToken, DateTimeOffset accessTokenExpiresAtUtc)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        await SaveAsync();
    }

    public async Task SignOutAsync()
    {
        AccessToken = null;
        RefreshToken = null;
        UserName = null;
        try
        {
            await browserStorage.DeleteAsync(StorageKey);
        }
        catch (InvalidOperationException)
        {
            // The browser connection is gone; nothing to delete.
        }
        Changed?.Invoke();
    }

    /// <summary>Reads the tokens kept in this browser tab (call after the first render, when scripts can run).</summary>
    public async Task RestoreAsync()
    {
        if (IsSignedIn)
        {
            return;
        }
        try
        {
            var stored = await browserStorage.GetAsync<StoredSession>(StorageKey);
            if (stored.Success && stored.Value is { } session && !string.IsNullOrEmpty(session.AccessToken))
            {
                UserName = session.UserName;
                AccessToken = session.AccessToken;
                RefreshToken = session.RefreshToken;
                AccessTokenExpiresAtUtc = session.AccessTokenExpiresAtUtc;
                Changed?.Invoke();
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.Security.Cryptography.CryptographicException)
        {
            // Stored data from an earlier run that cannot be read any more: sign in again.
        }
    }

    private async Task SaveAsync()
    {
        await browserStorage.SetAsync(
            StorageKey,
            new StoredSession(UserName, AccessToken, RefreshToken, AccessTokenExpiresAtUtc));
    }

    private sealed record StoredSession(
        string? UserName,
        string? AccessToken,
        string? RefreshToken,
        DateTimeOffset AccessTokenExpiresAtUtc);
}
