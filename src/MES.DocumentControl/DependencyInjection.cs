using Microsoft.Extensions.DependencyInjection;

namespace MES.DocumentControl;

public static class DependencyInjection
{
    /// <summary>Registers controlled documents, revisions and acknowledgements.</summary>
    public static IServiceCollection AddMesDocumentControl(this IServiceCollection services)
    {
        services.AddScoped<IDocumentControlService, DocumentControlService>();
        return services;
    }
}
