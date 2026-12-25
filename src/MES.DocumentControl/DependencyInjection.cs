using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.DocumentControl;

public static class DependencyInjection
{
    /// <summary>Registers controlled documents, revisions and acknowledgements.</summary>
    public static IServiceCollection AddMesDocumentControl(this IServiceCollection services)
    {
        services.AddScoped<IDocumentControlService, DocumentControlService>();
        services.AddExcelListExport<DocumentDto>("documents", "Controlled documents", "Documents", Permissions.Documents.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IDocumentControlService>().ListAsync(page, new DocumentFilter(null, null, true), cancellationToken));
        return services;
    }
}
