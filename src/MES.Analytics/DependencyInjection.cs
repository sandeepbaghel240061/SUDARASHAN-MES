using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Analytics;

public static class DependencyInjection
{
    /// <summary>
    /// Registers KPIs, series, forecasts, anomaly detection, the digital twin and the client of the optional Python
    /// service. Configure <see cref="AnalyticsOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesAnalytics(this IServiceCollection services)
    {
        services.AddHttpClient<IPythonServiceClient, PythonServiceClient>(PythonServiceClient.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IDigitalTwinService, DigitalTwinService>();
        return services;
    }
}
