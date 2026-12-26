using MES.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MES.IntegrationTests;

/// <summary>
/// The organization filter (units and parent records) must turn into SQL for every table on both supported
/// relational providers. Nothing is executed, so no SQL Server is needed to check the SQL Server translation.
/// </summary>
public class OrganizationFilterTranslationTests
{
    [Theory]
    [InlineData("SqlServer")]
    [InlineData("PostgreSql")]
    public void Every_table_query_with_the_organization_filter_translates_to_sql(string provider)
    {
        var builder = new DbContextOptionsBuilder<MesDbContext>();
        if (provider == "SqlServer")
        {
            builder.UseSqlServer("Server=localhost;Database=unused;User Id=sa;Password=unused;TrustServerCertificate=true");
        }
        else
        {
            builder.UseNpgsql("Host=localhost;Database=unused");
        }
        using var dbContext = new MesDbContext(builder.Options);
        var setMethod = typeof(DbContext).GetMethods()
            .Single(method => method.Name == nameof(DbContext.Set) && method.IsGenericMethodDefinition && method.GetParameters().Length == 0);

        var failures = new List<string>();
        var translated = 0;
        foreach (var entityType in dbContext.Model.GetEntityTypes()
            .Where(candidate => !candidate.IsOwned() && candidate.ClrType.Namespace?.StartsWith("MES.Domain", StringComparison.Ordinal) == true))
        {
            try
            {
                var query = (IQueryable)setMethod.MakeGenericMethod(entityType.ClrType).Invoke(dbContext, null)!;
                _ = query.ToQueryString();
                translated++;
            }
            catch (Exception exception)
            {
                failures.Add($"{entityType.ClrType.Name}: {exception.InnerException?.Message ?? exception.Message}");
            }
        }

        failures.ShouldBeEmpty();
        translated.ShouldBeGreaterThan(150);
    }
}
