using MES.Application.Abstractions;
using MES.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace MES.Infrastructure.Security;

internal sealed class PasswordVerifier(UserManager<MesUser> users, ICurrentUser currentUser) : IPasswordVerifier
{
    public async Task<bool> VerifyCurrentUserAsync(string? password, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId || string.IsNullOrEmpty(password))
        {
            return false;
        }
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
        {
            return false;
        }
        if (await users.CheckPasswordAsync(user, password))
        {
            return true;
        }
        await users.AccessFailedAsync(user);
        return false;
    }
}
