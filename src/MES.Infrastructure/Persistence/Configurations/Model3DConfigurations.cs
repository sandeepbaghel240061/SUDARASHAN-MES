using MES.Domain.Models3D;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- models3d schema (3D models for the shop floor) -----------------------------------------------

internal sealed class Model3DConfiguration : IEntityTypeConfiguration<Model3D>
{
    public void Configure(EntityTypeBuilder<Model3D> builder)
    {
        Cfg.Coded(builder, "Models", Schemas.Models3D);
        builder.Property(model => model.Name).HasMaxLength(200).IsRequired();
        builder.Property(model => model.Description).HasMaxLength(1000);
        builder.Property(model => model.Revision).HasMaxLength(20).IsRequired();
        builder.Property(model => model.FileName).HasMaxLength(260).IsRequired();
        builder.Property(model => model.Format).HasConversion<string>().HasMaxLength(20);
        builder.Property(model => model.ContentSha256).HasMaxLength(64).IsRequired();
        builder.Property(model => model.PartNames).HasMaxLength(8000).IsRequired();
        builder.Ignore(model => model.PartNameList);
        builder.HasMany(model => model.Links).WithOne().HasForeignKey(link => link.Model3DId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(model => model.Annotations).WithOne().HasForeignKey(annotation => annotation.Model3DId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(model => model.Links).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(model => model.Annotations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class Model3DContentConfiguration : IEntityTypeConfiguration<Model3DContent>
{
    public void Configure(EntityTypeBuilder<Model3DContent> builder)
    {
        builder.ToTable("Contents", Schemas.Models3D);
        Cfg.Auditable(builder);
        builder.Property(content => content.Bytes).IsRequired();
        builder.HasIndex("TenantId", nameof(Model3DContent.Model3DId)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasOne<Model3D>().WithMany().HasForeignKey(content => content.Model3DId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class Model3DLinkConfiguration : IEntityTypeConfiguration<Model3DLink>
{
    public void Configure(EntityTypeBuilder<Model3DLink> builder)
    {
        builder.ToTable("Links", Schemas.Models3D);
        builder.Property(link => link.TargetKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(link => link.TargetCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(link => new { link.Model3DId, link.TargetKind, link.TargetCode }).IsUnique();
        builder.HasIndex(link => new { link.TargetKind, link.TargetCode });
    }
}

internal sealed class Model3DAnnotationConfiguration : IEntityTypeConfiguration<Model3DAnnotation>
{
    public void Configure(EntityTypeBuilder<Model3DAnnotation> builder)
    {
        builder.ToTable("Annotations", Schemas.Models3D);
        builder.Property(annotation => annotation.Title).HasMaxLength(200).IsRequired();
        builder.Property(annotation => annotation.Instruction).HasMaxLength(2000);
        builder.Property(annotation => annotation.AnchorPosition).HasMaxLength(100);
        builder.Property(annotation => annotation.HighlightPart).HasMaxLength(200);
        builder.Property(annotation => annotation.CameraPosition).HasMaxLength(100);
        builder.Property(annotation => annotation.CameraTarget).HasMaxLength(100);
        builder.HasIndex(annotation => new { annotation.Model3DId, annotation.StepNumber });
    }
}
