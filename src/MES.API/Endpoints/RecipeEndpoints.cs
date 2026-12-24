using MES.Domain.Recipes;
using MES.Recipes;

namespace MES.API.Endpoints;

/// <summary>Master recipes and batch records.</summary>
internal static class RecipeEndpoints
{
    public static RouteGroupBuilder MapRecipeEndpoints(this RouteGroupBuilder api)
    {
        var recipes = api.MapGroup("/recipes").WithTags("Recipes");
        recipes.MapGet("", ([AsParameters] PageQuery pageQuery, RecipeStatus? status, string? productMaterialCode, IRecipeService service, CancellationToken cancellationToken)
            => service.ListAsync(pageQuery.ToRequest(), new RecipeFilter(status, productMaterialCode), cancellationToken));
        recipes.MapGet("/{id:guid}", (Guid id, IRecipeService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));
        recipes.MapPost("", async (CreateRecipeRequest request, IRecipeService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/v1/recipes/{created.Id}", created);
        });
        recipes.MapPost("/{id:guid}/phases", (Guid id, AddRecipePhaseRequest request, IRecipeService service, CancellationToken cancellationToken) => service.AddPhaseAsync(id, request, cancellationToken));
        recipes.MapPost("/{id:guid}/ingredients", (Guid id, AddRecipeIngredientRequest request, IRecipeService service, CancellationToken cancellationToken) => service.AddIngredientAsync(id, request, cancellationToken));
        recipes.MapPost("/{id:guid}/parameters", (Guid id, AddRecipeParameterRequest request, IRecipeService service, CancellationToken cancellationToken) => service.AddParameterAsync(id, request, cancellationToken));
        recipes.MapPost("/{id:guid}/release", (Guid id, IRecipeService service, CancellationToken cancellationToken) => service.ReleaseAsync(id, cancellationToken))
            .WithSummary("Freezes the recipe revision. Needs at least one phase and one ingredient.");
        recipes.MapPost("/{id:guid}/obsolete", (Guid id, IRecipeService service, CancellationToken cancellationToken) => service.MakeObsoleteAsync(id, cancellationToken));
        recipes.MapPost("/{id:guid}/revisions", (Guid id, NewRevisionRequest request, IRecipeService service, CancellationToken cancellationToken) => service.NewRevisionAsync(id, request, cancellationToken))
            .WithSummary("Copies the recipe into a new draft revision.");

        var batches = api.MapGroup("/batches").WithTags("Batches");
        batches.MapGet("", ([AsParameters] PageQuery pageQuery, BatchStatus? status, string? recipeCode, IBatchService service, CancellationToken cancellationToken)
            => service.ListAsync(pageQuery.ToRequest(), new BatchFilter(status, recipeCode), cancellationToken));
        batches.MapGet("/{id:guid}", (Guid id, IBatchService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken))
            .WithSummary("The batch record: ingredients, phases, recorded values and deviations.");
        batches.MapPost("", async (CreateBatchRequest request, IBatchService service, CancellationToken cancellationToken) =>
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return Results.Created($"/api/v1/batches/{created.Id}", created);
        });
        batches.MapPost("/{id:guid}/start", (Guid id, IBatchService service, CancellationToken cancellationToken) => service.StartAsync(id, cancellationToken));
        batches.MapPost("/{id:guid}/ingredients/{ingredientId:guid}/weigh", (Guid id, Guid ingredientId, WeighIngredientRequest request, IBatchService service, CancellationToken cancellationToken) => service.WeighIngredientAsync(id, ingredientId, request, cancellationToken));
        batches.MapPost("/{id:guid}/phases/{sequence:int}/start", (Guid id, int sequence, IBatchService service, CancellationToken cancellationToken) => service.StartPhaseAsync(id, sequence, cancellationToken));
        batches.MapPost("/{id:guid}/phases/{sequence:int}/values", (Guid id, int sequence, RecordBatchValueRequest request, IBatchService service, CancellationToken cancellationToken) => service.RecordValueAsync(id, sequence, request, cancellationToken));
        batches.MapPost("/{id:guid}/phases/{sequence:int}/complete", (Guid id, int sequence, IBatchService service, CancellationToken cancellationToken) => service.CompletePhaseAsync(id, sequence, cancellationToken));
        batches.MapPost("/{id:guid}/complete", (Guid id, CompleteBatchRequest request, IBatchService service, CancellationToken cancellationToken) => service.CompleteAsync(id, request, cancellationToken));
        batches.MapPost("/{id:guid}/abort", (Guid id, AbortBatchRequest request, IBatchService service, CancellationToken cancellationToken) => service.AbortAsync(id, request, cancellationToken));
        return api;
    }
}
