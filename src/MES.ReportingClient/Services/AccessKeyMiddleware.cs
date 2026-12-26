using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace MES.ReportingClient.Services;

/// <summary>
/// Guards the report endpoints. With an access key configured, callers must send it in the X-Reporting-Key header.
/// Without one, only this computer may call them. The page asks the visitor to type the same key (see ReportingSession).
/// </summary>
public sealed class AccessKeyMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Reporting-Key";

    public async Task InvokeAsync(HttpContext context, IOptions<ReportingClientOptions> options)
    {
        var configuredKey = options.Value.AccessKey;

        // No key configured: the whole application answers only this computer.
        if (string.IsNullOrEmpty(configuredKey) && !IsLoopback(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("No access key is configured, so only this computer may connect.");
            return;
        }

        // Key configured: report requests carry it in a header (the page asks the visitor to type it once).
        if (!string.IsNullOrEmpty(configuredKey)
            && context.Request.Path.StartsWithSegments("/api/reports")
            && !KeysMatch(context.Request.Headers[HeaderName].ToString(), configuredKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("A valid X-Reporting-Key is required.");
            return;
        }

        await next(context);
    }

    private static bool IsLoopback(HttpContext context)
    {
        return context.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
    }

    internal static bool KeysMatch(string givenKey, string configuredKey)
    {
        var givenBytes = Encoding.UTF8.GetBytes(givenKey);
        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        return givenBytes.Length == configuredBytes.Length && CryptographicOperations.FixedTimeEquals(givenBytes, configuredBytes);
    }
}
