using MES.Domain.Custom;
using MES.ProcessEngine.Custom;
using MES.ProcessEngine.Custom.Projects;

namespace MES.API.Endpoints;

/// <summary>
/// Custom items of the Process Builder: tables, functions, operations and forms made by developers, the rows of
/// custom tables and the submission of custom forms.
/// </summary>
internal static class CustomEndpoints
{
    public static RouteGroupBuilder MapCustomEndpoints(this RouteGroupBuilder api)
    {
        var custom = api.MapGroup("/custom").WithTags("Custom items");

        // ---- projects (solutions) ----
        custom.MapGet("/projects/templates", (IProjectService projectService) => projectService.Templates())
            .WithSummary("Starter templates for projects: assembly, quality, WMS, reporting.");
        custom.MapPost(
            "/projects",
            (CreateProjectRequest request, IProjectService projectService, CancellationToken cancellationToken)
                => projectService.CreateFromTemplateAsync(request, cancellationToken))
            .WithSummary("Creates a project and its items as drafts from a template (custom.design).");
        custom.MapPost(
            "/projects/{code}/copy",
            (string code, CopyProjectRequest request, IProjectService projectService, CancellationToken cancellationToken)
                => projectService.CopyAsync(code, request, cancellationToken))
            .WithSummary("Copies a project (for example the sample) under a new code, as drafts (custom.design).");
        custom.MapGet(
            "/projects/menu",
            (IProjectService projectService, CancellationToken cancellationToken) => projectService.MenuAsync(cancellationToken))
            .WithSummary("Menus of the projects that are switched on and open to the signed-in person.");
        custom.MapPost(
            "/projects/import",
            (ImportProjectRequest request, IProjectService projectService, CancellationToken cancellationToken)
                => projectService.ImportAsync(request, cancellationToken))
            .WithSummary("Imports a project package as drafts (custom.design).");
        custom.MapGet(
            "/projects/{code}/explorer",
            (string code, IProjectService projectService, CancellationToken cancellationToken) => projectService.ExplorerAsync(code, cancellationToken));
        custom.MapPost(
            "/projects/{code}/enabled",
            (string code, SetProjectEnabledRequest request, IProjectService projectService, CancellationToken cancellationToken)
                => projectService.SetEnabledAsync(code, request, cancellationToken))
            .WithSummary("Switches a published project on or off for the whole tenant or one plant (custom.publish).");
        custom.MapGet(
            "/projects/{code}/package",
            (string code, IProjectService projectService, CancellationToken cancellationToken) => projectService.ExportAsync(code, cancellationToken));
        custom.MapGet(
            "/projects/{code}/screens/{key}",
            (string code, string key, IProjectService projectService, CancellationToken cancellationToken) => projectService.ScreenAsync(code, key, cancellationToken));
        custom.MapPost(
            "/projects/{code}/screens/{key}/start",
            (string code, string key, IProjectService projectService, CancellationToken cancellationToken) => projectService.StartProcessAsync(code, key, cancellationToken));

        custom.MapGet(
            "/items",
            (CustomKind? kind, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.ListAsync(kind, cancellationToken))
            .WithSummary("Custom items, optionally of one kind (custom.read or process.read).");
        custom.MapGet(
            "/items/{kind}/{code}",
            (CustomKind kind, string code, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.GetAsync(kind, code, cancellationToken));
        custom.MapPut(
            "/items/{kind}/{code}",
            (CustomKind kind, string code, SaveCustomItemRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.SaveAsync(kind, code, request, cancellationToken))
            .WithSummary("Creates the item or saves its draft (custom.design).");
        custom.MapPost(
            "/items/{kind}/{code}/publish",
            (CustomKind kind, string code, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.PublishAsync(kind, code, cancellationToken))
            .WithSummary("Publishes the draft; the person who last changed it cannot (custom.publish).");
        custom.MapPost(
            "/items/{kind}/{code}/discard-draft",
            (CustomKind kind, string code, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.DiscardDraftAsync(kind, code, cancellationToken));
        custom.MapPost(
            "/items/{kind}/{code}/active",
            (CustomKind kind, string code, ActiveRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.SetActiveAsync(kind, code, request.Active, cancellationToken));
        custom.MapDelete(
            "/items/{kind}/{code}",
            async (CustomKind kind, string code, ICustomItemService itemService, CancellationToken cancellationToken) =>
            {
                await itemService.DeleteAsync(kind, code, cancellationToken);
                return Results.NoContent();
            })
            .WithSummary("Deletes an item that was never published.");
        custom.MapGet(
            "/operations",
            (ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.OperationsAsync(cancellationToken))
            .WithSummary("Published, active custom operations with their settings and outcomes (for the designer).");
        custom.MapPost(
            "/functions/test",
            (TestFunctionRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.TestFunctionAsync(request, cancellationToken))
            .WithSummary("Runs a function definition on arguments without saving it.");

        custom.MapGet(
            "/tables/{code}/rows",
            (string code, HttpContext httpContext, int? skip, int? take, ICustomItemService itemService, CancellationToken cancellationToken) =>
            {
                // Every query parameter other than skip and take is a column filter: ?name=value.
                var filter = httpContext.Request.Query
                    .Where(pair => !pair.Key.Equals("skip", StringComparison.OrdinalIgnoreCase) && !pair.Key.Equals("take", StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(pair => pair.Key, pair => (string?)pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);
                return itemService.RowsAsync(code, filter, skip ?? 0, take ?? 100, cancellationToken);
            })
            .WithSummary("Rows of a custom table; other query parameters filter by column (custom.data).");
        custom.MapPost(
            "/tables/{code}/rows",
            (string code, CustomRowValuesRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.AddRowAsync(code, request, cancellationToken));
        custom.MapPut(
            "/tables/{code}/rows/{rowId:guid}",
            (string code, Guid rowId, CustomRowValuesRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.UpdateRowAsync(code, rowId, request, cancellationToken));
        custom.MapDelete(
            "/tables/{code}/rows/{rowId:guid}",
            async (string code, Guid rowId, ICustomItemService itemService, CancellationToken cancellationToken) =>
            {
                await itemService.DeleteRowAsync(code, rowId, cancellationToken);
                return Results.NoContent();
            });
        custom.MapPost(
            "/tables/{code}/archive",
            (string code, ArchiveRowsRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.ArchiveRowsAsync(code, request, cancellationToken))
            .WithSummary("Moves rows older than the given days to the historical database (ODS).");
        custom.MapGet(
            "/tables/{code}/archived-rows",
            (string code, int? skip, int? take, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.ArchivedRowsAsync(code, skip ?? 0, take ?? 100, cancellationToken))
            .WithSummary("Archived rows of a custom table, read from the historical database.");

        custom.MapGet(
            "/forms",
            (ICustomItemService itemService, CancellationToken cancellationToken) => itemService.FormsAsync(cancellationToken))
            .WithSummary("Published, active forms an operator can open (custom.submit).");
        custom.MapGet(
            "/forms/{code}",
            (string code, ICustomItemService itemService, CancellationToken cancellationToken) => itemService.FormAsync(code, cancellationToken));
        custom.MapPost(
            "/forms/{code}/submit",
            (string code, SubmitFormRequest request, ICustomItemService itemService, CancellationToken cancellationToken)
                => itemService.SubmitFormAsync(code, request, cancellationToken))
            .WithSummary("Submits a published custom form (custom.submit).");
        return api;
    }
}
