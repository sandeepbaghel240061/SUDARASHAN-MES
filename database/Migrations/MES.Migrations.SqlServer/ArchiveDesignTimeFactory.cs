using MES.Infrastructure;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MES.Migrations.SqlServer;

/// <summary>
/// Used only by the dotnet-ef tool to build the SqlServer model of the historical database (ODS).
/// Set MES_ARCHIVE_DESIGN_CONNECTION to override the connection string when applying migrations from the command line.
/// </summary>
public sealed class ArchiveDesignTimeFactory : IDesignTimeDbContextFactory<MesArchiveDbContext>
{
    public MesArchiveDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MES_ARCHIVE_DESIGN_CONNECTION")
            ?? "Server=localhost;Database=SudarshanODS;Integrated Security=True;TrustServerCertificate=True";
        var builder = new DbContextOptionsBuilder<MesArchiveDbContext>();
        DependencyInjection.ConfigureArchiveProvider(builder, DatabaseProvider.SqlServer, connection);
        return new MesArchiveDbContext(builder.Options);
    }
}
