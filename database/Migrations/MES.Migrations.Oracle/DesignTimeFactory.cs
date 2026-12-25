using MES.Infrastructure;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MES.Migrations.Oracle;

/// <summary>
/// Used only by the dotnet-ef tool to build the Oracle model. Set MES_DESIGN_CONNECTION to override
/// the connection string when applying migrations from the command line.
/// </summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<MesDbContext>
{
    public MesDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MES_DESIGN_CONNECTION") ?? "User Id=sudarshan_pds;Password=change_me;Data Source=localhost:1521/FREEPDB1";
        var builder = new DbContextOptionsBuilder<MesDbContext>();
        DependencyInjection.ConfigureProvider(builder, DatabaseProvider.Oracle, connection);
        return new MesDbContext(builder.Options);
    }
}
