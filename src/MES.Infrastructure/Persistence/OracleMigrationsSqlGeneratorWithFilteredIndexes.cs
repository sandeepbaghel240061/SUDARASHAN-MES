using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Oracle.EntityFrameworkCore.Migrations;

namespace MES.Infrastructure.Persistence;

/// <summary>
/// Oracle has no filtered indexes ("unique among the rows that are not deleted"). The same rule is written as a unique
/// function-based index: every column is wrapped in CASE WHEN "IsDeleted" = 0 THEN column END, so a deleted row has only
/// empty (NULL) key values, and Oracle does not store index entries whose key values are all NULL. The result is the same
/// uniqueness as the filtered unique index on SQL Server and PostgreSQL.
/// </summary>
public sealed class OracleMigrationsSqlGeneratorWithFilteredIndexes : OracleMigrationsSqlGenerator
{
    private static readonly Regex NotNullColumnPattern = new("\"(?<column>[^\"]+)\" IS NOT NULL", RegexOptions.Compiled);

    public OracleMigrationsSqlGeneratorWithFilteredIndexes(
        MigrationsSqlGeneratorDependencies dependencies,
        Oracle.EntityFrameworkCore.Infrastructure.Internal.IOracleOptions oracleOptions)
        : base(dependencies, oracleOptions)
    {
    }

    protected override void Generate(
        CreateIndexOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true)
    {
        var filter = operation.Filter;
        if (string.IsNullOrWhiteSpace(filter))
        {
            base.Generate(operation, model, builder, terminate);
            return;
        }

        var notDeletedFilter = filter.Contains("\"IsDeleted\"", StringComparison.Ordinal);
        if (!notDeletedFilter || !operation.IsUnique)
        {
            // Other filters ("column IS NOT NULL") are the normal behaviour of an Oracle index; non-unique indexes need no filter.
            operation.Filter = null;
            try
            {
                base.Generate(operation, model, builder, terminate);
            }
            finally
            {
                operation.Filter = filter;
            }
            return;
        }

        var columnsThatMustHaveValue = NotNullColumnPattern.Matches(filter)
            .Select(match => match.Groups["column"].Value)
            .ToHashSet(StringComparer.Ordinal);

        var keyExpressions = operation.Columns.Select(columnName =>
        {
            var condition = "\"IsDeleted\" = 0";
            if (columnsThatMustHaveValue.Count > 0)
            {
                condition += " AND " + string.Join(
                    " AND ",
                    columnsThatMustHaveValue.Select(column => Dependencies.SqlGenerationHelper.DelimitIdentifier(column) + " IS NOT NULL"));
            }
            return $"CASE WHEN {condition} THEN {Dependencies.SqlGenerationHelper.DelimitIdentifier(columnName)} END";
        });

        builder
            .Append("CREATE UNIQUE INDEX ")
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
            .Append(" ON ")
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Table, operation.Schema))
            .Append(" (")
            .Append(string.Join(", ", keyExpressions))
            .Append(")");

        if (terminate)
        {
            builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
            EndStatement(builder);
        }
    }
}
