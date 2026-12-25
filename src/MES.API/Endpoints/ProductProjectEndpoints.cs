using MES.ProductProjects;

namespace MES.API.Endpoints;

/// <summary>Product projects: a product with BOM, routing and serial numbers set up in one call, and a sample order walkthrough.</summary>
internal static class ProductProjectEndpoints
{
    public static RouteGroupBuilder MapProductProjectEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/product-projects").WithTags("Product projects");

        group.MapGet("/", (IProductProjectService service, CancellationToken cancellationToken) => service.ListAsync(cancellationToken))
            .WithSummary("Products with the state of their BOM, routing and serial scheme.");
        group.MapGet("/template", (string? productCode) => ProductProjectTemplates.CentrifugalPump(string.IsNullOrWhiteSpace(productCode) ? "SAMPLE-PUMP" : productCode))
            .WithSummary("The sample pump project. Change codes and lists, then post it back to create your own product.");
        group.MapPost("/", async (ProductProjectRequest request, IProductProjectService service, CancellationToken cancellationToken) =>
                Results.Created("/api/v1/product-projects", await service.CreateAsync(request, cancellationToken)))
            .WithSummary("Creates material, product, released BOM and routing, and the serial scheme in one step.");
        group.MapPost("/walkthrough", (WalkthroughRequest request, IProductProjectService service, CancellationToken cancellationToken) => service.RunWalkthroughAsync(request, cancellationToken))
            .WithSummary("Runs a sample order through the product: create, release, unit numbers, report every operation, complete, receive into stock.");
        return api;
    }
}
