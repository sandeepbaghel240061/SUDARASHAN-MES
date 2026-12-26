using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.ShopSupport;

public static class DependencyInjection
{
    /// <summary>Registers time and labor, label printing and issue management.</summary>
    public static IServiceCollection AddMesShopSupport(this IServiceCollection services)
    {
        services.TryAddSingleton<ILabelTransport, TcpLabelTransport>();
        services.AddScoped<ITimeLaborService, TimeLaborService>();
        services.AddScoped<ILabelService, LabelService>();
        services.AddScoped<IIssueService, IssueService>();
        return services;
    }
}
