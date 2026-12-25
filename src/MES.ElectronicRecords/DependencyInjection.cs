using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.ElectronicRecords;

public static class DependencyInjection
{
    /// <summary>Registers electronic manufacturing records: designs, reports, signatures and sign-off.</summary>
    public static IServiceCollection AddMesElectronicRecords(this IServiceCollection services)
    {
        services.AddScoped<IEmrDefinitionService, EmrDefinitionService>();
        services.AddExcelListExport<EmrDefinitionSummaryDto>("emr-definitions", "Electronic record definitions", "Records", Permissions.ElectronicRecords.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IEmrDefinitionService>().ListAsync(page, cancellationToken));
        services.AddScoped<IEmrReportService, EmrReportService>();
        return services;
    }
}
