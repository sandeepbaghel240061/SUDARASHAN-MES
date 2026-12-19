using Microsoft.Extensions.DependencyInjection;

namespace MES.Pharmaceutical;

public static class DependencyInjection
{
    /// <summary>Registers the pharmaceutical package: batch record review and electronic signatures.</summary>
    public static IServiceCollection AddMesPharmaceutical(this IServiceCollection services)
    {
        services.AddScoped<ISignatureService, SignatureService>();
        services.AddScoped<IBatchReviewService, BatchReviewService>();
        return services;
    }
}
