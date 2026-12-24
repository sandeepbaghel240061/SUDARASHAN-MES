using MES.Shared.Help;

namespace MES.GlobalProcessManager.Services;

/// <summary>Serves the help as stand-alone HTML pages: /help (index) and /help/page?route=/some/path.</summary>
public static class HelpEndpoints
{
    public static IEndpointRouteBuilder MapHelpPages(this IEndpointRouteBuilder endpoints, HelpApplication application)
    {
        endpoints.MapGet("/help", () => Results.Content(
            HelpHtmlRenderer.RenderIndexPage(HelpCatalog.Topics.Where(topic => topic.Application == application)),
            "text/html"))
            .AllowAnonymous();

        endpoints.MapGet("/help/page", (string? route) =>
        {
            var topic = HelpCatalog.Find(route, application) ?? HelpCatalog.General;
            return Results.Content(HelpHtmlRenderer.RenderPage(topic), "text/html");
        }).AllowAnonymous();
        return endpoints;
    }
}
