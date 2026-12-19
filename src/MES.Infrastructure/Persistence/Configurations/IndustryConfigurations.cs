using MES.Domain.Automotive;
using MES.Domain.Electronics;
using MES.Domain.MasterData;
using MES.Domain.Pharmaceutical;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- automotive schema ---------------------------------------------------------------------------

internal sealed class FmeaStudyConfiguration : IEntityTypeConfiguration<FmeaStudy>
{
    public void Configure(EntityTypeBuilder<FmeaStudy> builder)
    {
        Cfg.Coded(builder, "FmeaStudies", Schemas.Automotive);
        builder.Property(study => study.Name).HasMaxLength(200).IsRequired();
        builder.Property(study => study.Team).HasMaxLength(500);
        builder.Property(study => study.Description).HasMaxLength(1000);
        builder.Property(study => study.ReleasedBy).HasMaxLength(256);
        builder.Property(study => study.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(study => study.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Product>().WithMany().HasForeignKey(study => study.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(study => study.Lines).WithOne().HasForeignKey(line => line.FmeaStudyId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(study => study.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class FmeaLineConfiguration : IEntityTypeConfiguration<FmeaLine>
{
    public void Configure(EntityTypeBuilder<FmeaLine> builder)
    {
        builder.ToTable("FmeaLines", Schemas.Automotive);
        builder.Property(line => line.ItemOrStep).HasMaxLength(200).IsRequired();
        builder.Property(line => line.FunctionOrRequirement).HasMaxLength(500);
        builder.Property(line => line.FailureMode).HasMaxLength(500).IsRequired();
        builder.Property(line => line.Effect).HasMaxLength(500);
        builder.Property(line => line.Cause).HasMaxLength(500);
        builder.Property(line => line.PreventionControl).HasMaxLength(500);
        builder.Property(line => line.DetectionControl).HasMaxLength(500);
        builder.Property(line => line.SpecialCharacteristic).HasMaxLength(20);
        builder.Property(line => line.RecommendedAction).HasMaxLength(500);
        builder.Property(line => line.Responsible).HasMaxLength(200);
        builder.Property(line => line.ActionTaken).HasMaxLength(500);
        builder.Ignore(line => line.Rpn);
        builder.Ignore(line => line.Priority);
        builder.Ignore(line => line.HasCompletedAction);
        builder.Ignore(line => line.RemainingRpn);
        builder.Ignore(line => line.RemainingPriority);
        builder.HasIndex(line => new { line.FmeaStudyId, line.LineNumber }).IsUnique();
    }
}

internal sealed class PpapSubmissionConfiguration : IEntityTypeConfiguration<PpapSubmission>
{
    public void Configure(EntityTypeBuilder<PpapSubmission> builder)
    {
        builder.ToTable("PpapSubmissions", Schemas.Automotive);
        Cfg.Auditable(builder);
        builder.Property(submission => submission.Number).HasMaxLength(50).IsRequired();
        builder.Property(submission => submission.PartRevision).HasMaxLength(50).IsRequired();
        builder.Property(submission => submission.Notes).HasMaxLength(1000);
        builder.Property(submission => submission.PreparedBy).HasMaxLength(256).IsRequired();
        builder.Property(submission => submission.SubmittedBy).HasMaxLength(256);
        builder.Property(submission => submission.DecidedBy).HasMaxLength(256);
        builder.Property(submission => submission.DecisionComment).HasMaxLength(1000);
        builder.Property(submission => submission.Level).HasConversion<string>().HasMaxLength(20);
        builder.Property(submission => submission.Reason).HasConversion<string>().HasMaxLength(30);
        builder.Property(submission => submission.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(submission => submission.IsFinished);
        builder.HasIndex(submission => new { submission.TenantId, submission.Number }).IsUnique();
        builder.HasIndex(submission => new { submission.TenantId, submission.ProductId });
        builder.HasOne<Product>().WithMany().HasForeignKey(submission => submission.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(submission => submission.Elements)
            .WithOne()
            .HasForeignKey(element => element.PpapSubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(submission => submission.Elements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class PpapElementConfiguration : IEntityTypeConfiguration<PpapElement>
{
    public void Configure(EntityTypeBuilder<PpapElement> builder)
    {
        builder.ToTable("PpapElements", Schemas.Automotive);
        builder.Property(element => element.Reference).HasMaxLength(500);
        builder.Property(element => element.Comment).HasMaxLength(1000);
        builder.Property(element => element.Type).HasConversion<string>().HasMaxLength(50);
        builder.Property(element => element.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(element => new { element.PpapSubmissionId, element.Type }).IsUnique();
    }
}

// ---- pharmaceutical schema -----------------------------------------------------------------------

internal sealed class ElectronicSignatureConfiguration : IEntityTypeConfiguration<ElectronicSignature>
{
    public void Configure(EntityTypeBuilder<ElectronicSignature> builder)
    {
        builder.ToTable("ElectronicSignatures", Schemas.Pharmaceutical);
        Cfg.Auditable(builder);
        builder.Property(signature => signature.SignerUserName).HasMaxLength(256).IsRequired();
        builder.Property(signature => signature.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(signature => signature.RecordDigest).HasMaxLength(100).IsRequired();
        builder.Property(signature => signature.Comment).HasMaxLength(1000);
        builder.Property(signature => signature.PreviousSignatureHash).HasMaxLength(100);
        builder.Property(signature => signature.SignatureHash).HasMaxLength(100).IsRequired();
        builder.Property(signature => signature.Meaning).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(signature => signature.Manifest);
        builder.Ignore(signature => signature.IsIntact);
        builder.HasIndex(signature => new { signature.TenantId, signature.EntityType, signature.EntityId, signature.SignedAtUtc });
    }
}

internal sealed class BatchRecordReviewConfiguration : IEntityTypeConfiguration<BatchRecordReview>
{
    public void Configure(EntityTypeBuilder<BatchRecordReview> builder)
    {
        builder.ToTable("BatchReviews", Schemas.Pharmaceutical);
        Cfg.Auditable(builder);
        builder.Property(review => review.Number).HasMaxLength(50).IsRequired();
        builder.Property(review => review.OrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(review => review.BatchNumber).HasMaxLength(100);
        builder.Property(review => review.OpenedBy).HasMaxLength(256).IsRequired();
        builder.Property(review => review.ReviewedBy).HasMaxLength(256);
        builder.Property(review => review.DecidedBy).HasMaxLength(256);
        builder.Property(review => review.DecisionComment).HasMaxLength(1000);
        builder.Property(review => review.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(review => review.IsFinished);
        builder.HasIndex(review => new { review.TenantId, review.Number }).IsUnique();
        builder.HasIndex(review => new { review.TenantId, review.ProductionOrderId });
        builder
            .HasOne<ProductionOrder>()
            .WithMany()
            .HasForeignKey(review => review.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(review => review.Items).WithOne().HasForeignKey(item => item.BatchRecordReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(review => review.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BatchReviewItemConfiguration : IEntityTypeConfiguration<BatchReviewItem>
{
    public void Configure(EntityTypeBuilder<BatchReviewItem> builder)
    {
        builder.ToTable("BatchReviewItems", Schemas.Pharmaceutical);
        builder.Property(item => item.Description).HasMaxLength(500).IsRequired();
        builder.Property(item => item.ReferenceType).HasMaxLength(50);
        builder.Property(item => item.Comment).HasMaxLength(1000);
        builder.Property(item => item.ReviewedBy).HasMaxLength(256);
        builder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Result).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(item => item.IsSettled);
    }
}

// ---- electronics schema --------------------------------------------------------------------------

internal sealed class MoistureSensitiveItemConfiguration : IEntityTypeConfiguration<MoistureSensitiveItem>
{
    public void Configure(EntityTypeBuilder<MoistureSensitiveItem> builder)
    {
        Cfg.Coded(builder, "MoistureItems", Schemas.Electronics);
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.StorageLocation).HasMaxLength(100);
        builder.Property(item => item.Notes).HasMaxLength(500);
        builder.Property(item => item.LabelFloorLifeHours).HasPrecision(10, 2);
        builder.Property(item => item.AccumulatedExposureHours).HasPrecision(12, 4);
        builder.Property(item => item.MoistureLevel).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(item => item.FloorLifeHours);
        builder.Ignore(item => item.IsFinished);
        builder.HasIndex(item => new { item.TenantId, item.Status });
        builder.HasOne<Material>().WithMany().HasForeignKey(item => item.MaterialId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SolderPasteJarConfiguration : IEntityTypeConfiguration<SolderPasteJar>
{
    public void Configure(EntityTypeBuilder<SolderPasteJar> builder)
    {
        Cfg.Coded(builder, "SolderPasteJars", Schemas.Electronics);
        builder.Property(jar => jar.SupplierLotNumber).HasMaxLength(100);
        builder.Property(jar => jar.StorageLocation).HasMaxLength(100);
        builder.Property(jar => jar.OpenedBy).HasMaxLength(256);
        builder.Property(jar => jar.UsedOn).HasMaxLength(200);
        builder.Property(jar => jar.EndReason).HasMaxLength(500);
        builder.Property(jar => jar.MinimumThawHours).HasPrecision(8, 2);
        builder.Property(jar => jar.MaximumOutOfRefrigeratorHours).HasPrecision(8, 2);
        builder.Property(jar => jar.MaximumUseHours).HasPrecision(8, 2);
        builder.Property(jar => jar.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(jar => jar.IsFinished);
        builder.Ignore(jar => jar.ReadyAtUtc);
        builder.Ignore(jar => jar.OutOfRefrigeratorLimitAtUtc);
        builder.Ignore(jar => jar.UseLimitAtUtc);
        builder.Ignore(jar => jar.MustBeUsedBeforeUtc);
        builder.HasIndex(jar => new { jar.TenantId, jar.Status });
        builder.HasOne<Material>().WithMany().HasForeignKey(jar => jar.MaterialId).OnDelete(DeleteBehavior.Restrict);
    }
}
