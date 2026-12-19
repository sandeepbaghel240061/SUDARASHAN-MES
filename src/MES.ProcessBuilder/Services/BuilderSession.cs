namespace MES.ProcessBuilder.Services;

/// <summary>Who is signed in to the Process Builder and the access token used for the MES API.</summary>
public sealed class BuilderSession
{
    public string? AccessToken { get; private set; }

    public string? RefreshToken { get; private set; }

    public DateTimeOffset AccessTokenExpiresAtUtc { get; private set; }

    public string? UserName { get; private set; }

    public bool IsSignedIn => !string.IsNullOrEmpty(AccessToken);

    public event Action? Changed;

    public void SignIn(string userName, string accessToken, string refreshToken, DateTimeOffset accessTokenExpiresAtUtc)
    {
        UserName = userName;
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        Changed?.Invoke();
    }

    public void UpdateTokens(string accessToken, string refreshToken, DateTimeOffset accessTokenExpiresAtUtc)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
    }

    public void SignOut()
    {
        AccessToken = null;
        RefreshToken = null;
        UserName = null;
        Changed?.Invoke();
    }
}
