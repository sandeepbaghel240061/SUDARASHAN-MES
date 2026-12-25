using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MES.Infrastructure.Persistence;

/// <summary>
/// The few places where the model must be shaped differently for Oracle. SQL Server and PostgreSQL are not touched.
/// <list type="number">
/// <item>Oracle has no schemas inside one database user. The schema of every table becomes a name prefix
/// (production.WorkOrders becomes production_WorkOrders), so one Oracle user can hold the whole MES.</item>
/// <item>Oracle stores an empty text as NULL. Required text columns therefore become nullable and a NULL is read back as
/// an empty text, so code that saves "" keeps working.</item>
/// <item>Texts without a maximum length become NCLOB (Oracle would otherwise limit them to 2000 characters).</item>
/// </list>
/// </summary>
public static class OracleModelAdjustments
{
    private static readonly ValueConverter<string, string> NullAsEmptyTextConverter = new(
        value => value,
        value => value ?? string.Empty,
        convertsNulls: true);

    public static void Apply(ModelBuilder modelBuilder)
    {
        var defaultSchema = modelBuilder.Model.GetDefaultSchema();

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (tableName is not null)
            {
                var schema = entityType.GetSchema() ?? defaultSchema;
                if (!string.IsNullOrEmpty(schema) && !tableName.StartsWith(schema + "_", StringComparison.Ordinal))
                {
                    entityType.SetTableName(schema + "_" + tableName);
                }
                entityType.SetSchema(null);
            }

            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType != typeof(string))
                {
                    continue;
                }

                var isKey = property.IsPrimaryKey() || property.IsForeignKey();
                // NVARCHAR2 holds at most 2000 characters (4000 bytes) unless the server uses extended string sizes.
                var tooLongForVarchar = property.GetMaxLength() is > 2000;
                if ((property.GetMaxLength() is null || tooLongForVarchar) && property.GetColumnType() is null && !isKey && !IsInIndex(property))
                {
                    property.SetColumnType("NCLOB");
                }

                if (!property.IsNullable && !isKey && property.GetValueConverter() is null)
                {
                    property.IsNullable = true;
                    property.SetValueConverter(NullAsEmptyTextConverter);
                }
            }
        }

        modelBuilder.HasDefaultSchema(null);
    }

    private static bool IsInIndex(IMutableProperty property)
    {
        return property.GetContainingIndexes().Any();
    }
}
