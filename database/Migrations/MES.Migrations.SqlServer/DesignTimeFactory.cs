using MES.Infrastructure;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MES.Migrations.SqlServer;

/// <summary>
/// Used only by the dotnet-ef tool to build the SqlServer model. Set MES_DESIGN_CONNECTION to override
/// the connection string when applying migrations from the command line.
/// </summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<MesDbContext>
{
    public MesDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MES_DESIGN_CONNECTION") ?? "Server=localhost,1433;Database=SudarashanMes;User Id=sa;Password=Your_strong_password1;TrustServerCertificate=True";
        var builder = new DbContextOptionsBuilder<MesDbContext>();
        DependencyInjection.ConfigureProvider(builder, DatabaseProvider.SqlServer, connection);
        return new MesDbContext(builder.Options);
    }
}
