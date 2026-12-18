using MES.Infrastructure;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MES.Migrations.PostgreSql;

/// <summary>
/// Used only by the dotnet-ef tool to build the PostgreSql model. Set MES_DESIGN_CONNECTION to override
/// the connection string when applying migrations from the command line.
/// </summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<MesDbContext>
{
    public MesDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MES_DESIGN_CONNECTION") ?? "Host=localhost;Port=5432;Database=sudarashan_mes;Username=postgres;Password=postgres";
        var builder = new DbContextOptionsBuilder<MesDbContext>();
        DependencyInjection.ConfigureProvider(builder, DatabaseProvider.PostgreSql, connection);
        return new MesDbContext(builder.Options);
    }
}
