namespace MES.Application.Abstractions;

/// <summary>
/// A module that adds its own sample records when Seed:DemoData is on (never in Production). Every record it makes
/// has a code that starts with DEMO-, so the demo reset can remove it again without touching real data.
/// </summary>
public interface IDemoDataContributor
{
    /// <summary>Creates the sample records that do not exist yet.</summary>
    Task SeedAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken);

    /// <summary>Removes the sample records of this module (used before they are created again).</summary>
    Task ResetAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken);
}
