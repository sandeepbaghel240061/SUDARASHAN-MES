using MES.Domain.SupplierQuality;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- supplierquality schema (supplier corrective action requests) ---------------------------------

internal sealed class SupplierCorrectiveActionConfiguration : IEntityTypeConfiguration<SupplierCorrectiveAction>
{
    public void Configure(EntityTypeBuilder<SupplierCorrectiveAction> builder)
    {
        builder.ToTable("SupplierCorrectiveActions", Schemas.SupplierQuality);
        Cfg.Auditable(builder);
        builder.Property(scar => scar.Number).HasMaxLength(50).IsRequired();
        builder.Property(scar => scar.SupplierCode).HasMaxLength(50).IsRequired();
        builder.Property(scar => scar.Title).HasMaxLength(200).IsRequired();
        builder.Property(scar => scar.Description).HasMaxLength(2000);
        builder.Property(scar => scar.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(scar => scar.RequestedBy).HasMaxLength(256).IsRequired();
        builder.Property(scar => scar.RootCause).HasMaxLength(2000);
        builder.Property(scar => scar.SupplierAction).HasMaxLength(2000);
        builder.Property(scar => scar.ClosingComment).HasMaxLength(1000);
        builder.Property(scar => scar.ClosedBy).HasMaxLength(256);
        builder.HasIndex("TenantId", nameof(SupplierCorrectiveAction.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(scar => new { scar.SupplierId, scar.Status });
    }
}
