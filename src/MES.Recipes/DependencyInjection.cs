using MES.Shared.Security;
using MES.Application.Spreadsheets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Recipes;

public static class DependencyInjection
{
    /// <summary>Registers master recipes (phases, parameters, ingredients, revisions) and batch records.</summary>
    public static IServiceCollection AddMesRecipes(this IServiceCollection services)
    {
        services.AddScoped<RecipeService>();
        services.AddScoped<IRecipeService>(provider => provider.GetRequiredService<RecipeService>());
        services.AddScoped<IBatchService>(provider => provider.GetRequiredService<RecipeService>());
        services.AddExcelListExport<RecipeDto>("recipes", "Recipes", "Production", Permissions.Recipes.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IRecipeService>().ListAsync(page, new RecipeFilter(null, null), cancellationToken));
        services.AddExcelListExport<BatchDto>("batches", "Batches", "Production", Permissions.Recipes.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IBatchService>().ListAsync(page, new BatchFilter(null, null), cancellationToken));
        return services;
    }
}
