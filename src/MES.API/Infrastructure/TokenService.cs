using System.Security.Cryptography;
using MES.Application.Security;
using MES.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MES.API.Infrastructure;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "sudarashan-mes";
    public string Audience { get; set; } = "sudarashan-mes-api";
    /// <summary>HMAC-SHA256 key, at least 32 bytes. Supply via secrets or environment, never source control.</summary>
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 7;

    public SymmetricSecurityKey Key()
    {
        if (System.Text.Encoding.UTF8.GetByteCount(SigningKey) < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");
        return new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(SigningKey));
    }
}

public sealed record TokenResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshTokenExpiresAtUtc, bool MustChangePassword);

internal sealed class TokenService(IOptions<JwtOptions> options, IMesAuthenticationService auth)
{
    public async Task<TokenResponse> IssueAsync(AuthenticationOutcome outcome, CancellationToken ct)
    {
        var o = options.Value;
        var now = DateTimeOffset.UtcNow;
        var accessExpires = now.AddMinutes(o.AccessTokenMinutes);
        var principal = MesPrincipalFactory.Create(outcome.UserId!.Value, outcome.UserName!, outcome.DisplayName ?? outcome.UserName!, outcome.TenantId!.Value, outcome.SessionId!.Value, "jwt");
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            Subject = (System.Security.Claims.ClaimsIdentity)principal.Identity!,
            NotBefore = now.UtcDateTime,
            IssuedAt = now.UtcDateTime,
            Expires = accessExpires.UtcDateTime,
            SigningCredentials = new SigningCredentials(o.Key(), SecurityAlgorithms.HmacSha256),
        });
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var refreshExpires = now.AddDays(o.RefreshTokenDays);
        await auth.SetRefreshTokenAsync(outcome.SessionId.Value, refresh, refreshExpires, ct);
        return new TokenResponse(token, accessExpires, refresh, refreshExpires, outcome.MustChangePassword);
    }
}
