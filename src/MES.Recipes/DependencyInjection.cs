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
        return services;
    }
}
