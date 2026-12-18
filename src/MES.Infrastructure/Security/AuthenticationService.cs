using System.Security.Cryptography;
using System.Text;
using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Security;
using MES.Domain.Audit;
using MES.Domain.Security;
using MES.Infrastructure.Identity;
using MES.Infrastructure.Persistence;
using MES.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MES.Infrastructure.Security;

internal sealed class AuthenticationService(
    MesDbContext db,
    UserManager<MesUser> users,
    ICurrentUser currentUser,
    IAuditTrail audit,
    IMemoryCache cache,
    IClock clock) : IMesAuthenticationService
{
    private static readonly TimeSpan SessionCacheTtl = TimeSpan.FromSeconds(30);

    public async Task<AuthenticationOutcome> AuthenticateAsync(LoginRequest request, ClientInfo client, TimeSpan sessionLifetime, CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var name = (request.UserName ?? "").Trim();
        var user = await users.FindByNameAsync(name) ?? (name.Contains('@') ? await users.FindByEmailAsync(name) : null);

        async Task<AuthenticationOutcome> Fail(LoginResult result)
        {
            db.LoginAttempts.Add(new LoginAttempt(user?.TenantId, user?.Id, name, result, client.Client, client.IpAddress, client.UserAgent, now));
            await db.SaveChangesAsync(ct);
            return new AuthenticationOutcome(result, user?.Id, user?.TenantId, null, user?.UserName, user?.DisplayName, false);
        }

        if (user is null)
        {
            // Spend comparable time to a real check so user names cannot be probed by timing.
            new PasswordHasher<MesUser>().HashPassword(new MesUser(), request.Password ?? "");
            return await Fail(LoginResult.InvalidCredentials);
        }
        if (!user.IsActive) return await Fail(LoginResult.Inactive);
        if (await users.IsLockedOutAsync(user)) return await Fail(LoginResult.LockedOut);

        if (!await users.CheckPasswordAsync(user, request.Password ?? ""))
        {
            await users.AccessFailedAsync(user);
            return await Fail(await users.IsLockedOutAsync(user) ? LoginResult.LockedOut : LoginResult.InvalidCredentials);
        }

        if (await users.GetTwoFactorEnabledAsync(user))
        {
            if (string.IsNullOrWhiteSpace(request.MfaCode)) return await Fail(LoginResult.MfaRequired);
            var code = request.MfaCode.Replace(" ", "").Replace("-", "");
            if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            {
                await users.AccessFailedAsync(user);
                return await Fail(LoginResult.InvalidMfaCode);
            }
        }

        await users.ResetAccessFailedCountAsync(user);
        user.LastLoginAtUtc = now;
        await users.UpdateAsync(user);

        var session = new UserSession(user.TenantId, user.Id, client.Client, client.IpAddress, client.UserAgent, now, now.Add(sessionLifetime));
        db.UserSessions.Add(session);
        db.LoginAttempts.Add(new LoginAttempt(user.TenantId, user.Id, user.UserName!, LoginResult.Succeeded, client.Client, client.IpAddress, client.UserAgent, now));
        await db.SaveChangesAsync(ct);
        return new AuthenticationOutcome(LoginResult.Succeeded, user.Id, user.TenantId, session.Id, user.UserName, user.DisplayName, user.MustChangePassword);
    }

    public async Task<bool> IsSessionActiveAsync(Guid sessionId, CancellationToken ct = default)
    {
        var key = SessionKey(sessionId);
        if (cache.TryGetValue(key, out bool active)) return active;
        var now = clock.UtcNow;
        active = await (from s in db.UserSessions.AsNoTracking()
                        join u in db.Users.AsNoTracking() on s.UserId equals u.Id
                        where s.Id == sessionId && s.RevokedAtUtc == null && s.ExpiresAtUtc > now && u.IsActive
                        select s.Id).AnyAsync(ct);
        if (active)
        {
            // Record activity at most once per cache period.
            await db.UserSessions.Where(s => s.Id == sessionId).ExecuteUpdateAsync(u => u.SetProperty(s => s.LastSeenAtUtc, now), ct);
        }
        cache.Set(key, active, SessionCacheTtl);
        return active;
    }

    public async Task SignOutAsync(Guid sessionId, CancellationToken ct = default)
    {
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null) return;
        session.Revoke(currentUser.UserName ?? "self", "Signed out", clock.UtcNow);
        await db.SaveChangesAsync(ct);
        cache.Remove(SessionKey(sessionId));
    }

    public async Task SetRefreshTokenAsync(Guid sessionId, string refreshToken, DateTimeOffset expiresAtUtc, CancellationToken ct = default)
    {
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct) ?? throw new NotFoundException("Session", sessionId);
        session.RotateRefreshToken(Hash(refreshToken), expiresAtUtc);
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthenticationOutcome?> FindByRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var now = clock.UtcNow;
        var row = await (from s in db.UserSessions.AsNoTracking()
                         join u in db.Users.AsNoTracking() on s.UserId equals u.Id
                         where s.RefreshTokenHash == hash && s.RevokedAtUtc == null && s.ExpiresAtUtc > now && u.IsActive
                         select new { s.Id, UserId = u.Id, u.TenantId, u.UserName, u.DisplayName, u.MustChangePassword }).FirstOrDefaultAsync(ct);
        return row is null ? null : new AuthenticationOutcome(LoginResult.Succeeded, row.UserId, row.TenantId, row.Id, row.UserName, row.DisplayName, row.MustChangePassword);
    }

    public async Task ChangeOwnPasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await RequireUserAsync();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword ?? "");
        IdentityErrors.ThrowIfFailed(result, "NewPassword");
        user.MustChangePassword = false;
        user.PasswordChangedAtUtc = clock.UtcNow;
        await users.UpdateAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), "Password changed by user");
        await db.SaveChangesAsync(ct);
    }

    public async Task<MfaSetupDto> BeginMfaSetupAsync(CancellationToken ct = default)
    {
        var user = await RequireUserAsync();
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await users.ResetAuthenticatorKeyAsync(user);
            key = await users.GetAuthenticatorKeyAsync(user);
        }
        var label = Uri.EscapeDataString($"SUDARASHAN-MES:{user.UserName}");
        var uri = $"otpauth://totp/{label}?secret={key}&issuer={Uri.EscapeDataString("SUDARASHAN-MES")}&digits=6";
        return new MfaSetupDto(FormatKey(key!), uri);
    }

    public async Task EnableMfaAsync(MfaCodeRequest request, CancellationToken ct = default)
    {
        var user = await RequireUserAsync();
        var code = (request.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            throw new ValidationFailedException("Code", "The verification code is not valid.");
        await users.SetTwoFactorEnabledAsync(user, true);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), "Multi-factor authentication enabled");
        await db.SaveChangesAsync(ct);
    }

    public async Task DisableMfaAsync(MfaCodeRequest request, CancellationToken ct = default)
    {
        var user = await RequireUserAsync();
        var code = (request.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            throw new ValidationFailedException("Code", "The verification code is not valid.");
        await users.SetTwoFactorEnabledAsync(user, false);
        await users.ResetAuthenticatorKeyAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), "Multi-factor authentication disabled");
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> GetProfileAsync(CancellationToken ct = default)
    {
        var user = await RequireUserAsync();
        return await UserAdministrationService.ToDtoAsync(db, user, clock, ct);
    }

    private async Task<MesUser> RequireUserAsync()
    {
        if (currentUser.UserId is not { } id) throw new UnauthenticatedException();
        return await users.FindByIdAsync(id.ToString()) ?? throw new UnauthenticatedException();
    }

    internal static string SessionKey(Guid sessionId) => $"mes:session:{sessionId}";

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string FormatKey(string key)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < key.Length; i += 4) sb.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
        return sb.ToString().TrimEnd().ToLowerInvariant();
    }
}

internal static class IdentityErrors
{
    public static void ThrowIfFailed(IdentityResult result, string field)
    {
        if (result.Succeeded) return;
        throw new ValidationFailedException(new Dictionary<string, string[]> { [field] = result.Errors.Select(e => e.Description).ToArray() });
    }
}
