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
    MesDbContext dbContext,
    UserManager<MesUser> users,
    ICurrentUser currentUser,
    IAuditTrail audit,
    IMemoryCache cache,
    IClock clock) : IMesAuthenticationService
{
    private static readonly TimeSpan SessionCacheTtl = TimeSpan.FromSeconds(30);

    public async Task<AuthenticationOutcome> AuthenticateAsync(
        LoginRequest request,
        ClientInfo client,
        TimeSpan sessionLifetime,
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var name = (request.UserName ?? "").Trim();
        var user = await users.FindByNameAsync(name)
            ?? (name.Contains('@') ? await users.FindByEmailAsync(name) : null);

        async Task<AuthenticationOutcome> Fail(LoginResult result)
        {
            dbContext.LoginAttempts.Add(new LoginAttempt(
                user?.TenantId,
                user?.Id,
                name,
                result,
                client.Client,
                client.IpAddress,
                client.UserAgent,
                now));
            await dbContext.SaveChangesAsync(cancellationToken);
            return new AuthenticationOutcome(
                result,
                user?.Id,
                user?.TenantId,
                null,
                user?.UserName,
                user?.DisplayName,
                false);
        }

        if (user is null)
        {
            // Spend comparable time to a real check so user names cannot be probed by timing.
            new PasswordHasher<MesUser>().HashPassword(new MesUser(), request.Password ?? "");
            return await Fail(LoginResult.InvalidCredentials);
        }
        if (!user.IsActive)
        {
            return await Fail(LoginResult.Inactive);
        }
        if (await users.IsLockedOutAsync(user))
        {
            return await Fail(LoginResult.LockedOut);
        }

        if (!await users.CheckPasswordAsync(user, request.Password ?? ""))
        {
            await users.AccessFailedAsync(user);
            return await Fail(await users.IsLockedOutAsync(user)
                ? LoginResult.LockedOut
                : LoginResult.InvalidCredentials);
        }

        if (await users.GetTwoFactorEnabledAsync(user))
        {
            if (string.IsNullOrWhiteSpace(request.MfaCode))
            {
                return await Fail(LoginResult.MfaRequired);
            }
            var code = request.MfaCode.Replace(" ", "").Replace("-", "");
            if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            {
                await users.AccessFailedAsync(user);
                return await Fail(LoginResult.InvalidMfaCode);
            }
        }

        if (user.AccessFailedCount > 0)
        {
            await users.ResetAccessFailedCountAsync(user);
        }

        // A direct update, not UserManager.UpdateAsync: the same account may sign in several times at once (a shared
        // terminal account, a client that retries), and updating the whole user row would make those requests fail
        // with a concurrency conflict. Found by the performance tests.
        await dbContext.Set<MesUser>()
            .Where(signedInUser => signedInUser.Id == user.Id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(signedInUser => signedInUser.LastLoginAtUtc, now),
                cancellationToken);

        var session = new UserSession(
            user.TenantId,
            user.Id,
            client.Client,
            client.IpAddress,
            client.UserAgent,
            now,
            now.Add(sessionLifetime));
        dbContext.UserSessions.Add(session);
        dbContext.LoginAttempts.Add(new LoginAttempt(
            user.TenantId,
            user.Id,
            user.UserName!,
            LoginResult.Succeeded,
            client.Client,
            client.IpAddress,
            client.UserAgent,
            now));
        await dbContext.SaveChangesAsync(cancellationToken);
        return new AuthenticationOutcome(
            LoginResult.Succeeded,
            user.Id,
            user.TenantId,
            session.Id,
            user.UserName,
            user.DisplayName,
            user.MustChangePassword);
    }

    public async Task<bool> IsSessionActiveAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var key = SessionKey(sessionId);
        if (cache.TryGetValue(key, out bool active))
        {
            return active;
        }
        var now = clock.UtcNow;
        active = await (from userSession in dbContext.UserSessions.AsNoTracking()
                        join mesUser in dbContext.Users.AsNoTracking() on userSession.UserId equals mesUser.Id
                        where userSession.Id == sessionId
                            && userSession.RevokedAtUtc == null
                            && userSession.ExpiresAtUtc > now
                            && mesUser.IsActive
                        select userSession.Id).AnyAsync(cancellationToken);
        if (active)
        {
            // Record activity at most once per cache period.
            await dbContext.UserSessions
                .Where(userSession => userSession.Id == sessionId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(userSession => userSession.LastSeenAtUtc, now),
                    cancellationToken);
        }
        cache.Set(key, active, SessionCacheTtl);
        return active;
    }

    public async Task SignOutAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await dbContext.UserSessions.FirstOrDefaultAsync(
            userSession => userSession.Id == sessionId,
            cancellationToken);
        if (session is null)
        {
            return;
        }
        session.Revoke(currentUser.UserName ?? "self", "Signed out", clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        cache.Remove(SessionKey(sessionId));
    }

    public async Task SetRefreshTokenAsync(
        Guid sessionId,
        string refreshToken,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.UserSessions.FirstOrDefaultAsync(
            userSession => userSession.Id == sessionId,
            cancellationToken)
            ?? throw new NotFoundException("Session", sessionId);
        session.RotateRefreshToken(Hash(refreshToken), expiresAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthenticationOutcome?> FindByRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var now = clock.UtcNow;
        var row = await (from userSession in dbContext.UserSessions.AsNoTracking()
                         join mesUser in dbContext.Users.AsNoTracking() on userSession.UserId equals mesUser.Id
                         where userSession.RefreshTokenHash == hash
                             && userSession.RevokedAtUtc == null
                             && userSession.ExpiresAtUtc > now
                             && mesUser.IsActive
                         select new
                         {
                             userSession.Id,
                             UserId = mesUser.Id,
                             mesUser.TenantId,
                             mesUser.UserName,
                             mesUser.DisplayName,
                             mesUser.MustChangePassword
                         }).FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : new AuthenticationOutcome(
                LoginResult.Succeeded,
                row.UserId,
                row.TenantId,
                row.Id,
                row.UserName,
                row.DisplayName,
                row.MustChangePassword);
    }

    public async Task ChangeOwnPasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireUserAsync();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword ?? "");
        IdentityErrors.ThrowIfFailed(result, "NewPassword");
        user.MustChangePassword = false;
        user.PasswordChangedAtUtc = clock.UtcNow;
        await users.UpdateAsync(user);
        audit.Record(AuditAction.SecurityEvent, nameof(MesUser), user.Id.ToString(), "Password changed by user");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<MfaSetupDto> BeginMfaSetupAsync(CancellationToken cancellationToken = default)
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

    public async Task EnableMfaAsync(MfaCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await RequireUserAsync();
        var code = (request.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            throw new ValidationFailedException("Code", "The verification code is not valid.");
        }
        await users.SetTwoFactorEnabledAsync(user, true);
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            "Multi-factor authentication enabled");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DisableMfaAsync(MfaCodeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await RequireUserAsync();
        var code = (request.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            throw new ValidationFailedException("Code", "The verification code is not valid.");
        }
        await users.SetTwoFactorEnabledAsync(user, false);
        await users.ResetAuthenticatorKeyAsync(user);
        audit.Record(
            AuditAction.SecurityEvent,
            nameof(MesUser),
            user.Id.ToString(),
            "Multi-factor authentication disabled");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var user = await RequireUserAsync();
        return await UserAdministrationService.ToDtoAsync(dbContext, user, clock, cancellationToken);
    }

    private async Task<MesUser> RequireUserAsync()
    {
        if (currentUser.UserId is not { } id)
        {
            throw new UnauthenticatedException();
        }
        return await users.FindByIdAsync(id.ToString()) ?? throw new UnauthenticatedException();
    }

    internal static string SessionKey(Guid sessionId) => $"mes:session:{sessionId}";

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string FormatKey(string key)
    {
        var builder = new StringBuilder();
        for (var index = 0; index < key.Length; index += 4)
        {
            builder.Append(key.AsSpan(index, Math.Min(4, key.Length - index))).Append(' ');
        }
        return builder.ToString().TrimEnd().ToLowerInvariant();
    }
}

internal static class IdentityErrors
{
    public static void ThrowIfFailed(IdentityResult result, string field)
    {
        if (result.Succeeded)
        {
            return;
        }
        throw new ValidationFailedException(new Dictionary<string, string[]> { [field] = result.Errors
            .Select(identityError => identityError.Description)
            .ToArray() });
    }
}
