using MES.Licensing;
using Microsoft.AspNetCore.Mvc;

namespace MES.API.Infrastructure;

/// <summary>
/// Enforces the licence on every request to the API, before the endpoint runs:
/// a module that is not part of the licence answers 403 (licence.feature_not_licensed); when the licence has ended and
/// the grace period is over, requests that would change data answer 403 (licence.read_only) while reading and exporting
/// keep working. Sign-in, the licence endpoints, the system pages and the machine gateways are always allowed, so that
/// nobody is locked out and no machine data is lost.
/// </summary>
internal sealed class LicenceEnforcementMiddleware(RequestDelegate next, ILogger<LicenceEnforcementMiddleware> logger)
{
    public const string StatusHeader = "X-Mes-Licence";
    public const string WarningHeader = "X-Mes-Licence-Warning";

    public async Task InvokeAsync(HttpContext context, ILicenceProvider licenceProvider)
    {
        var path = context.Request.Path.Value ?? "";
        if (!path.StartsWith("/api/v1", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var status = licenceProvider.Current;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[StatusHeader] = status.State.ToString();
            if (status.NeedsAttention)
            {
                context.Response.Headers[WarningHeader] = status.Title;
            }
            return Task.CompletedTask;
        });

        var match = LicenceFeatures.ResolveApiPath(path);
        var feature = match.Feature;
        if (feature is null)
        {
            // A path that is not in the catalog (a test makes sure there is none) is treated like a core module.
            feature = LicenceFeatures.Find(LicenceFeatures.Organization);
        }

        if (!status.IsLicensedFor(feature!))
        {
            logger.LogInformation("Request {Method} {Path} refused: module {Feature} is not licensed.", context.Request.Method, path, feature!.Code);
            await RefuseAsync(
                context,
                "licence.feature_not_licensed",
                $"The module '{feature.Name}' is not part of your licence. Ask your supplier to add it, then load the new licence in the Configuration Manager.",
                feature.Code);
            return;
        }

        if (status.Mode == LicenceMode.ReadOnly && IsWriteRequest(context.Request.Method) && !feature.WritableWhenReadOnly)
        {
            logger.LogInformation("Request {Method} {Path} refused: the licence is read only.", context.Request.Method, path);
            await RefuseAsync(
                context,
                "licence.read_only",
                status.Message,
                feature.Code);
            return;
        }

        await next(context);
    }

    private static bool IsWriteRequest(string method)
    {
        return !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));
    }

    private static async Task RefuseAsync(HttpContext context, string code, string message, string featureCode)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Licence",
            Detail = message,
            Instance = context.Request.Path,
        };
        problem.Extensions["licenceCode"] = code;
        problem.Extensions["feature"] = featureCode;
        problem.Extensions["correlationId"] = context.TraceIdentifier;
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
    }
}
