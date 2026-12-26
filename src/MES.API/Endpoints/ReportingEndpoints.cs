using System.Text;
using MES.Reporting;

namespace MES.API.Endpoints;

/// <summary>Reporting: datasets, ad hoc reports, CSV export and saved report definitions.</summary>
internal static class ReportingEndpoints
{
    public static RouteGroupBuilder MapReportingEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/reporting").WithTags("Reporting");

        group.MapGet(
            "/datasets",
            (IReportService reportService, CancellationToken cancellationToken) => reportService.ListDatasetsAsync(cancellationToken))
            .WithSummary("Datasets the current user may report on, with their fields.");
        group.MapPost(
            "/run",
            (ReportSpecification specification, IReportService reportService, CancellationToken cancellationToken)
                => reportService.RunAsync(specification, cancellationToken))
            .WithSummary("Runs a report that is not saved. A report never contains SQL; it chooses fields of a dataset.");
        group.MapPost(
            "/export",
            async (ReportSpecification specification, IReportService reportService, CancellationToken cancellationToken) =>
            TypedResults.File(
                Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(await reportService.ExportCsvAsync(specification, cancellationToken))).ToArray(),
                "text/csv",
                $"report-{specification.DatasetKey}-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv"))
            .WithSummary("Runs a report and returns it as a CSV file.");
        group.MapPost(
            "/export-excel",
            async (ReportSpecification specification, IReportService reportService, CancellationToken cancellationToken) =>
            TypedResults.File(
                await reportService.ExportExcelAsync(specification, cancellationToken),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"report-{specification.DatasetKey}-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx"))
            .WithSummary("Runs a report and returns it as an Excel workbook (.xlsx).");
        group.MapPost(
            "/export-pdf",
            async (ReportSpecification specification, IReportService reportService, CancellationToken cancellationToken) =>
            TypedResults.File(
                await reportService.ExportPdfAsync(specification, cancellationToken),
                "application/pdf",
                $"report-{specification.DatasetKey}-{DateTime.UtcNow:yyyyMMdd-HHmm}.pdf"))
            .WithSummary("Runs a report and returns it as a PDF file.");

        var saved = group.MapGroup("/saved");
        saved.MapGet("", (IReportService reportService, CancellationToken cancellationToken) => reportService.ListSavedAsync(cancellationToken));
        saved.MapGet(
            "/{id:guid}",
            (Guid id, IReportService reportService, CancellationToken cancellationToken) => reportService.GetSavedAsync(id, cancellationToken));
        saved.MapPost(
            "",
            async (ReportDefinitionRequest request, IReportService reportService, CancellationToken cancellationToken)
                => Results.Created(string.Empty, await reportService.SaveAsync(request, cancellationToken)));
        saved.MapPut(
            "/{id:guid}",
            (Guid id, ReportDefinitionRequest request, IReportService reportService, CancellationToken cancellationToken)
                => reportService.UpdateSavedAsync(id, request, cancellationToken));
        saved.MapDelete(
            "/{id:guid}",
            async (Guid id, IReportService reportService, CancellationToken cancellationToken) =>
            {
                await reportService.DeleteSavedAsync(id, cancellationToken);
                return Results.NoContent();
            });
        saved.MapPost(
            "/{id:guid}/run",
            (Guid id, IReportService reportService, CancellationToken cancellationToken) => reportService.RunSavedAsync(id, cancellationToken));

        var schedules = group.MapGroup("/schedules").WithSummary("Saved reports sent by e-mail on a schedule (CSV attachment).");
        schedules.MapGet("", (IReportScheduleService service, CancellationToken cancellationToken) => service.ListAsync(cancellationToken));
        schedules.MapPost("", async (ReportScheduleRequest request, IReportScheduleService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/v1/reporting/schedules/{created.Id}", created);
        });
        schedules.MapPut("/{id:guid}", (Guid id, ReportScheduleRequest request, IReportScheduleService service, CancellationToken cancellationToken) => service.UpdateAsync(id, request, cancellationToken));
        schedules.MapPost("/{id:guid}/activate", (Guid id, IReportScheduleService service, CancellationToken cancellationToken) => service.SetActiveAsync(id, true, cancellationToken));
        schedules.MapPost("/{id:guid}/deactivate", (Guid id, IReportScheduleService service, CancellationToken cancellationToken) => service.SetActiveAsync(id, false, cancellationToken));
        schedules.MapPost("/{id:guid}/run-now", (Guid id, IReportScheduleService service, CancellationToken cancellationToken) => service.RunNowAsync(id, cancellationToken));
        schedules.MapDelete("/{id:guid}", async (Guid id, IReportScheduleService service, CancellationToken cancellationToken) =>
        {
            await service.DeleteAsync(id, cancellationToken);
            return Results.NoContent();
        });
        return api;
    }
}
