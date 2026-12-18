using MES.Infrastructure;
using MES.Infrastructure.Archive;
using MES.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MES.Migrations.PostgreSql;

/// <summary>
/// Used only by the dotnet-ef tool to build the PostgreSql model of the historical database (ODS).
/// Set MES_ARCHIVE_DESIGN_CONNECTION to override the connection string when applying migrations from the command line.
/// </summary>
public sealed class ArchiveDesignTimeFactory : IDesignTimeDbContextFactory<MesArchiveDbContext>
{
    public MesArchiveDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MES_ARCHIVE_DESIGN_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=sudarashan_mes_archive;Username=postgres;Password=postgres";
        var builder = new DbContextOptionsBuilder<MesArchiveDbContext>();
        DependencyInjection.ConfigureArchiveProvider(builder, DatabaseProvider.PostgreSql, connection);
        return new MesArchiveDbContext(builder.Options);
    }
}
