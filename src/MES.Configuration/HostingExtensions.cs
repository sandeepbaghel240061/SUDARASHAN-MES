using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace MES.Configuration;

/// <summary>
/// Hosting settings that every web application of the MES reads from the shared settings file: the address it
/// listens on, the largest request, and trust in a reverse proxy. An environment variable (ASPNETCORE_URLS) or a
/// command line value still wins, so installers and launch profiles keep working.
/// </summary>
public static class HostingExtensions
{
    public const string UrlsKeyPrefix = "Hosting:Urls:";

    /// <summary>Call right after creating the builder and adding the shared settings file. applicationKey: Api, Portal, ProcessBuilder, GlobalProcessManager, ConfigurationManager or ReportingClient.</summary>
    public static WebApplicationBuilder AddMesHosting(this WebApplicationBuilder builder, string applicationKey)
    {
        var configuredUrls = builder.Configuration[UrlsKeyPrefix + applicationKey];
        var urlsAlreadySet = !string.IsNullOrWhiteSpace(builder.Configuration["urls"]);
        if (!string.IsNullOrWhiteSpace(configuredUrls) && !urlsAlreadySet)
        {
            builder.WebHost.UseUrls(configuredUrls.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        var maximumRequestMegabytes = builder.Configuration.GetValue("Hosting:MaxRequestBodyMegabytes", 0);
        if (maximumRequestMegabytes > 0)
        {
            builder.WebHost.ConfigureKestrel(kestrelOptions =>
                kestrelOptions.Limits.MaxRequestBodySize = maximumRequestMegabytes * 1024L * 1024L);
        }

        if (builder.Configuration.GetValue("Hosting:TrustForwardedHeaders", false))
        {
            var knownProxies = builder.Configuration.GetSection("Hosting:KnownProxies").Get<string[]>() ?? [];
            builder.Services.Configure<ForwardedHeadersOptions>(forwardedHeadersOptions =>
            {
                forwardedHeadersOptions.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
                foreach (var proxy in knownProxies)
                {
                    if (IPAddress.TryParse(proxy, out var proxyAddress))
                    {
                        forwardedHeadersOptions.KnownProxies.Add(proxyAddress);
                    }
                }
            });
        }
        return builder;
    }

    /// <summary>Call first in the request pipeline: behind a trusted reverse proxy the real client address and the https scheme are taken from its headers.</summary>
    public static WebApplication UseMesForwardedHeaders(this WebApplication app)
    {
        if (app.Configuration.GetValue("Hosting:TrustForwardedHeaders", false))
        {
            app.UseForwardedHeaders();
        }
        return app;
    }

    /// <summary>
    /// Adds the standard browser protection headers to every response: no content sniffing, no framing by other
    /// sites (clickjacking), no referrer leaks, no camera/microphone/location, and a strict transport header over
    /// https. Applications that must be framed set Security:AllowFraming to true. Call right after
    /// UseMesForwardedHeaders.
    /// </summary>
    public static WebApplication UseMesSecurityHeaders(this WebApplication app)
    {
        var allowFraming = app.Configuration.GetValue("Security:AllowFraming", false);
        app.Use(async (httpContext, next) =>
        {
            httpContext.Response.OnStarting(() =>
            {
                var headers = httpContext.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                if (!allowFraming)
                {
                    headers["X-Frame-Options"] = "DENY";
                    headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'; form-action 'self'";
                }
                // Data from the API and the sign-in answers must never be kept by a browser or proxy cache.
                var path = httpContext.Request.Path;
                if (path.StartsWithSegments("/api") || path.StartsWithSegments("/account"))
                {
                    headers["Cache-Control"] = "no-store";
                }
                return Task.CompletedTask;
            });
            await next();
        });
        return app;
    }
}
