using MES.Domain.ModelDefects;
using MES.Domain.Models3D;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- modeldefects schema (quality defects on 3D model parts) --------------------------------------

internal sealed class ModelComponentMappingConfiguration : IEntityTypeConfiguration<ModelComponentMapping>
{
    public void Configure(EntityTypeBuilder<ModelComponentMapping> builder)
    {
        builder.ToTable("ComponentMappings", Schemas.ModelDefects);
        Cfg.Auditable(builder);
        builder.Property(mapping => mapping.PartName).HasMaxLength(200).IsRequired();
        builder.Property(mapping => mapping.TargetKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(mapping => mapping.TargetCode).HasMaxLength(50).IsRequired();
        builder.Property(mapping => mapping.TargetName).HasMaxLength(200);
        builder.Property(mapping => mapping.Source).HasConversion<string>().HasMaxLength(30);
        builder.Property(mapping => mapping.Notes).HasMaxLength(500);
        builder.HasOne<Model3D>().WithMany().HasForeignKey(mapping => mapping.Model3DId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex("TenantId", nameof(ModelComponentMapping.Model3DId), nameof(ModelComponentMapping.PartName), nameof(ModelComponentMapping.TargetKind))
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(mapping => new { mapping.TargetKind, mapping.TargetCode });
    }
}

internal sealed class ModelDefectConfiguration : IEntityTypeConfiguration<ModelDefect>
{
    public void Configure(EntityTypeBuilder<ModelDefect> builder)
    {
        builder.ToTable("Defects", Schemas.ModelDefects);
        Cfg.Auditable(builder);
        builder.Property(defect => defect.Number).HasMaxLength(50).IsRequired();
        builder.Property(defect => defect.PartName).HasMaxLength(200).IsRequired();
        builder.Property(defect => defect.MarkerPosition).HasMaxLength(100);
        builder.Property(defect => defect.DefectTypeCode).HasMaxLength(50).IsRequired();
        builder.Property(defect => defect.ReasonCode).HasMaxLength(50);
        builder.Property(defect => defect.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(defect => defect.Quantity).HasPrecision(18, 3);
        builder.Property(defect => defect.Notes).HasMaxLength(2000);
        builder.Property(defect => defect.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(defect => defect.ReportedBy).HasMaxLength(256).IsRequired();
        builder.Property(defect => defect.ComponentKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(defect => defect.ComponentCode).HasMaxLength(50);
        builder.Property(defect => defect.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(defect => defect.LotNumber).HasMaxLength(100);
        builder.Property(defect => defect.SerialNumber).HasMaxLength(100);
        builder.Property(defect => defect.NonconformanceNumber).HasMaxLength(50);
        builder.Property(defect => defect.ResolutionComment).HasMaxLength(1000);
        builder.Property(defect => defect.ResolvedBy).HasMaxLength(256);
        builder.HasOne<Model3D>().WithMany().HasForeignKey(defect => defect.Model3DId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DefectCode>().WithMany().HasForeignKey(defect => defect.DefectCodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Nonconformance>().WithMany().HasForeignKey(defect => defect.NonconformanceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ReasonCode>().WithMany().HasForeignKey(defect => defect.ReasonCodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex("TenantId", nameof(ModelDefect.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(defect => new { defect.Model3DId, defect.OccurredAtUtc });
        builder.HasIndex(defect => new { defect.Model3DId, defect.PartName });
        builder.HasIndex(defect => defect.ProductionOrderNumber);
        builder.HasIndex(defect => defect.LotNumber);
    }
}

internal sealed class ModelDefectPhotoConfiguration : IEntityTypeConfiguration<ModelDefectPhoto>
{
    public void Configure(EntityTypeBuilder<ModelDefectPhoto> builder)
    {
        builder.ToTable("DefectPhotos", Schemas.ModelDefects);
        Cfg.Auditable(builder);
        builder.Property(photo => photo.ContentType).HasMaxLength(50).IsRequired();
        builder.Property(photo => photo.Bytes).IsRequired();
        builder.HasOne<ModelDefect>().WithMany().HasForeignKey(photo => photo.ModelDefectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex("TenantId", nameof(ModelDefectPhoto.ModelDefectId)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}
