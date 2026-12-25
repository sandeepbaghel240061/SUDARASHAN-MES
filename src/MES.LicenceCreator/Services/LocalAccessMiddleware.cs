using System.Net;

namespace MES.LicenceCreator.Services;

/// <summary>
/// The Licence Creator signs licences, so by default it answers only
/// requests that come from the computer it runs on. Set LicenceCreator:AllowRemoteAccess to true to open it
/// to other computers (then put it behind your own authentication, for example a reverse proxy with sign-in).
/// </summary>
public sealed class LocalAccessMiddleware(RequestDelegate next, bool allowRemoteAccess)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!allowRemoteAccess && !IsLocalRequest(context.Connection.RemoteIpAddress))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("The Licence Creator can only be opened on the computer it runs on.");
            return;
        }
        await next(context);
    }

    internal static bool IsLocalRequest(IPAddress? remoteAddress)
    {
        if (remoteAddress is null)
        {
            // In-process test server: no network address.
            return true;
        }
        if (remoteAddress.IsIPv4MappedToIPv6)
        {
            remoteAddress = remoteAddress.MapToIPv4();
        }
        return IPAddress.IsLoopback(remoteAddress);
    }
}
