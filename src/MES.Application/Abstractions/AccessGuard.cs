using MES.Application.Common;

namespace MES.Application.Abstractions;

internal sealed class AccessGuard(ICurrentUser currentUser, IPermissionService permissions) : IAccessGuard
{
    public async Task DemandAsync(string permission, CancellationToken cancellationToken = default)
    {
        if (!await HasAsync(permission, cancellationToken))
        {
            throw new ForbiddenException(permission);
        }
    }

    public async Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            throw new UnauthenticatedException();
        }
        var granted = await permissions.GetPermissionsAsync(userId, cancellationToken);
        return granted.Contains(permission);
    }

    public string ActorName => currentUser.UserName ?? throw new UnauthenticatedException();
}
