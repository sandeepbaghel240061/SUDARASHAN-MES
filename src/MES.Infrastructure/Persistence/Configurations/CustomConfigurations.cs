using MES.Domain.Custom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- custom schema: developer-made tables, functions, operations and forms -------------------------

internal sealed class CustomDefinitionConfiguration : IEntityTypeConfiguration<CustomDefinition>
{
    public void Configure(EntityTypeBuilder<CustomDefinition> builder)
    {
        builder.ToTable("CustomDefinitions", Schemas.Custom);
        Cfg.Auditable(builder);
        builder.Property(definition => definition.Code).HasMaxLength(50).IsRequired();
        builder.Property(definition => definition.Name).HasMaxLength(200).IsRequired();
        builder.Property(definition => definition.Description).HasMaxLength(2000);
        // The definition JSON has no fixed upper size (text on PostgreSQL, nvarchar(max) on SQL Server).
        builder.Property(definition => definition.DraftJson).IsRequired();
        builder.Property(definition => definition.LastEditedBy).HasMaxLength(256).IsRequired();
        builder.Property(definition => definition.PublishedBy).HasMaxLength(256);
        builder.HasIndex("TenantId", nameof(CustomDefinition.Kind), nameof(CustomDefinition.Code))
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class CustomTableRowConfiguration : IEntityTypeConfiguration<CustomTableRow>
{
    public void Configure(EntityTypeBuilder<CustomTableRow> builder)
    {
        builder.ToTable("CustomTableRows", Schemas.Custom);
        Cfg.Auditable(builder);
        builder.Property(row => row.DataJson).IsRequired();
        builder.HasIndex("TenantId", nameof(CustomTableRow.CustomTableId), "CreatedAtUtc");
        builder
            .HasOne<CustomDefinition>()
            .WithMany()
            .HasForeignKey(row => row.CustomTableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomProjectEnablementConfiguration : IEntityTypeConfiguration<CustomProjectEnablement>
{
    public void Configure(EntityTypeBuilder<CustomProjectEnablement> builder)
    {
        builder.ToTable("CustomProjectEnablements", Schemas.Custom);
        Cfg.Auditable(builder);
        builder.Property(enablement => enablement.ProjectCode).HasMaxLength(50).IsRequired();
        builder.Property(enablement => enablement.EnabledBy).HasMaxLength(256).IsRequired();
        builder.HasIndex("TenantId", nameof(CustomProjectEnablement.ProjectCode), nameof(CustomProjectEnablement.PlantId));
    }
}
