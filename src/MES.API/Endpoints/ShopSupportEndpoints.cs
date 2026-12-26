using MES.Domain.ShopSupport;
using MES.ShopSupport;

namespace MES.API.Endpoints;

/// <summary>Time and labor, label printing and issue management.</summary>
internal static class ShopSupportEndpoints
{
    public static RouteGroupBuilder MapShopSupportEndpoints(this RouteGroupBuilder api)
    {
        MapTimeLabor(api.MapGroup("/time-labor").WithTags("Time and labor"));
        MapLabels(api.MapGroup("/labels").WithTags("Label printing"));
        MapIssues(api.MapGroup("/issues").WithTags("Issues"));
        return api;
    }

    private static void MapTimeLabor(RouteGroupBuilder group)
    {
        group.MapGet("/activity-codes", (ITimeLaborService service, CancellationToken cancellationToken) => service.ListActivityCodesAsync(cancellationToken));
        group.MapPost("/activity-codes", (CreateActivityCodeRequest request, ITimeLaborService service, CancellationToken cancellationToken) => service.CreateActivityCodeAsync(request, cancellationToken));
        group.MapPost("/activity-codes/{id:guid}/deactivate", (Guid id, ITimeLaborService service, CancellationToken cancellationToken) => service.DeactivateActivityCodeAsync(id, cancellationToken));
        group.MapPost("/clock-in", (ClockInRequest request, ITimeLaborService service, CancellationToken cancellationToken) => service.ClockInAsync(request, cancellationToken))
            .WithSummary("Clocks in on an activity or order; an open record of the same person is closed at this moment.");
        group.MapPost("/clock-out", (ITimeLaborService service, CancellationToken cancellationToken) => service.ClockOutAsync(cancellationToken));
        group.MapGet("/current", (ITimeLaborService service, CancellationToken cancellationToken) => service.CurrentAsync(cancellationToken));
        group.MapGet("/records", ([AsParameters] PageQuery pageQuery, string? userName, AttendanceStatus? status, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, ITimeLaborService service, CancellationToken cancellationToken)
            => service.ListAsync(pageQuery.ToRequest(), new AttendanceFilter(userName, status, fromUtc, toUtc), cancellationToken));
        group.MapPost("/records/{id:guid}/correct", (Guid id, CorrectAttendanceRequest request, ITimeLaborService service, CancellationToken cancellationToken) => service.CorrectAsync(id, request, cancellationToken));
        group.MapPost("/records/{id:guid}/approve", (Guid id, ITimeLaborService service, CancellationToken cancellationToken) => service.ApproveAsync(id, cancellationToken));
        group.MapGet("/timesheet", (DateTimeOffset? fromUtc, DateTimeOffset? toUtc, ITimeLaborService service, CancellationToken cancellationToken) => service.TimesheetAsync(fromUtc, toUtc, cancellationToken));
    }

    private static void MapLabels(RouteGroupBuilder group)
    {
        group.MapGet("/printers", (ILabelService service, CancellationToken cancellationToken) => service.ListPrintersAsync(cancellationToken));
        group.MapPost("/printers", (CreatePrinterRequest request, ILabelService service, CancellationToken cancellationToken) => service.CreatePrinterAsync(request, cancellationToken));
        group.MapPost("/printers/{id:guid}/deactivate", (Guid id, ILabelService service, CancellationToken cancellationToken) => service.DeactivatePrinterAsync(id, cancellationToken));
        group.MapGet("/templates", (ILabelService service, CancellationToken cancellationToken) => service.ListTemplatesAsync(cancellationToken));
        group.MapPost("/templates", (CreateTemplateRequest request, ILabelService service, CancellationToken cancellationToken) => service.CreateTemplateAsync(request, cancellationToken));
        group.MapPost("/templates/{id:guid}/deactivate", (Guid id, ILabelService service, CancellationToken cancellationToken) => service.DeactivateTemplateAsync(id, cancellationToken));
        group.MapPost("/preview", (PrintLabelRequest request, ILabelService service, CancellationToken cancellationToken) => service.PreviewAsync(request, cancellationToken));
        group.MapPost("/print", (PrintLabelRequest request, ILabelService service, CancellationToken cancellationToken) => service.PrintAsync(request, cancellationToken));
        group.MapGet("/jobs", ([AsParameters] PageQuery pageQuery, ILabelService service, CancellationToken cancellationToken) => service.ListJobsAsync(pageQuery.ToRequest(), cancellationToken));
    }

    private static void MapIssues(RouteGroupBuilder group)
    {
        group.MapGet("", ([AsParameters] PageQuery pageQuery, IssueStatus? status, IssueSeverity? severity, IssueCategory? category, string? assignedTo, bool? overdueOnly, IIssueService service, CancellationToken cancellationToken)
            => service.ListAsync(pageQuery.ToRequest(), new IssueFilter(status, severity, category, assignedTo, overdueOnly ?? false), cancellationToken));
        group.MapPost("", async (ReportIssueRequest request, IIssueService service, CancellationToken cancellationToken) =>
        {
            var created = await service.ReportAsync(request, cancellationToken);
            return Results.Created($"/api/v1/issues/{created.Id}", created);
        });
        group.MapGet("/overview", (IIssueService service, CancellationToken cancellationToken) => service.OverviewAsync(cancellationToken));
        group.MapGet("/{id:guid}", (Guid id, IIssueService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        group.MapPost("/{id:guid}/assign", (Guid id, AssignIssueRequest request, IIssueService service, CancellationToken cancellationToken) => service.AssignAsync(id, request, cancellationToken));
        group.MapPost("/{id:guid}/comments", (Guid id, CommentIssueRequest request, IIssueService service, CancellationToken cancellationToken) => service.CommentAsync(id, request, cancellationToken));
        group.MapPost("/{id:guid}/resolve", (Guid id, ResolveIssueRequest request, IIssueService service, CancellationToken cancellationToken) => service.ResolveAsync(id, request, cancellationToken));
        group.MapPost("/{id:guid}/close", (Guid id, IIssueService service, CancellationToken cancellationToken) => service.CloseAsync(id, cancellationToken));
        group.MapPost("/{id:guid}/reopen", (Guid id, IIssueService service, CancellationToken cancellationToken) => service.ReopenAsync(id, cancellationToken));
        group.MapPost("/escalate-overdue", async (IIssueService service, CancellationToken cancellationToken) => new { escalated = await service.EscalateOverdueAsync(cancellationToken) });
    }
}
