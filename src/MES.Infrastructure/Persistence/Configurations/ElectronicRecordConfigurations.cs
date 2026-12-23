using MES.Domain.ElectronicRecords;
using MES.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- emr schema (electronic manufacturing records) -----------------------------------------------

internal sealed class EmrSignatureDefinitionConfiguration : IEntityTypeConfiguration<EmrSignatureDefinition>
{
    public void Configure(EntityTypeBuilder<EmrSignatureDefinition> builder)
    {
        Cfg.Coded(builder, "SignatureDefinitions", Schemas.ElectronicRecords);
        builder.Property(definition => definition.Description).HasMaxLength(500);
        builder
            .HasMany(definition => definition.Steps)
            .WithOne()
            .HasForeignKey(step => step.EmrSignatureDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(definition => definition.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrSignatureStepDefinitionConfiguration : IEntityTypeConfiguration<EmrSignatureStepDefinition>
{
    public void Configure(EntityTypeBuilder<EmrSignatureStepDefinition> builder)
    {
        builder.ToTable("SignatureStepDefinitions", Schemas.ElectronicRecords);
        builder.Property(step => step.Code).HasMaxLength(50).IsRequired();
        builder.Property(step => step.SignatureClass).HasMaxLength(50).IsRequired();
        builder.Property(step => step.RoleName).HasMaxLength(100).IsRequired();
        builder.Property(step => step.Description).HasMaxLength(500);
        builder.Property(step => step.Timeline).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(step => new { step.EmrSignatureDefinitionId, step.Code }).IsUnique();
    }
}

internal sealed class EmrDefinitionConfiguration : IEntityTypeConfiguration<EmrDefinition>
{
    public void Configure(EntityTypeBuilder<EmrDefinition> builder)
    {
        Cfg.Coded(builder, "Definitions", Schemas.ElectronicRecords);
        builder.Property(definition => definition.Name).HasMaxLength(200).IsRequired();
        builder.Property(definition => definition.Description).HasMaxLength(1000);
        builder.Property(definition => definition.KeyNames).HasMaxLength(500).IsRequired();
        builder.Property(definition => definition.Reference).HasMaxLength(500);
        builder.Ignore(definition => definition.KeyNameList);
        builder.HasMany(definition => definition.Records).WithOne().HasForeignKey(record => record.EmrDefinitionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(definition => definition.Records).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrRecordDefinitionConfiguration : IEntityTypeConfiguration<EmrRecordDefinition>
{
    public void Configure(EntityTypeBuilder<EmrRecordDefinition> builder)
    {
        builder.ToTable("RecordDefinitions", Schemas.ElectronicRecords);
        builder.Property(record => record.Name).HasMaxLength(100).IsRequired();
        builder.Property(record => record.Description).HasMaxLength(500);
        builder.Property(record => record.BreakdownCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(record => new { record.EmrDefinitionId, record.Name }).IsUnique();
        builder
            .HasOne<EmrSignatureDefinition>()
            .WithMany()
            .HasForeignKey(record => record.SignatureDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(record => record.Fields).WithOne().HasForeignKey(field => field.EmrRecordDefinitionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(record => record.Fields).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrFieldDefinitionConfiguration : IEntityTypeConfiguration<EmrFieldDefinition>
{
    public void Configure(EntityTypeBuilder<EmrFieldDefinition> builder)
    {
        builder.ToTable("FieldDefinitions", Schemas.ElectronicRecords);
        builder.Property(field => field.Name).HasMaxLength(100).IsRequired();
        builder.Property(field => field.Description).HasMaxLength(500);
        builder.Property(field => field.FieldType).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(field => new { field.EmrRecordDefinitionId, field.Name }).IsUnique();
    }
}

internal sealed class EmrHeaderConfiguration : IEntityTypeConfiguration<EmrHeader>
{
    public void Configure(EntityTypeBuilder<EmrHeader> builder)
    {
        builder.ToTable("Headers", Schemas.ElectronicRecords);
        Cfg.Auditable(builder);
        builder.Property(header => header.Number).HasMaxLength(50).IsRequired();
        builder.Property(header => header.DefinitionCode).HasMaxLength(50).IsRequired();
        builder.Property(header => header.DefinitionName).HasMaxLength(200).IsRequired();
        builder.Property(header => header.KeyText).HasMaxLength(400).IsRequired();
        builder.Property(header => header.Description).HasMaxLength(500);
        builder.Property(header => header.OrderNumber).HasMaxLength(50);
        builder.Property(header => header.OpenedBy).HasMaxLength(256).IsRequired();
        builder.Property(header => header.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(header => header.IsFinished);
        builder.Ignore(header => header.ProductionBlockingSignatures);
        builder.HasIndex(header => new { header.TenantId, header.Number }).IsUnique();
        builder.HasIndex(header => new { header.TenantId, header.EmrDefinitionId, header.KeyText }).IsUnique();
        builder.HasIndex(header => new { header.TenantId, header.Status });
        builder.HasIndex(header => header.ProductionOrderId);
        builder.HasOne<EmrDefinition>().WithMany().HasForeignKey(header => header.EmrDefinitionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProductionOrder>().WithMany().HasForeignKey(header => header.ProductionOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(header => header.Records).WithOne().HasForeignKey(record => record.EmrHeaderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(header => header.Records).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(header => header.Annotations).WithOne().HasForeignKey(annotation => annotation.EmrHeaderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(header => header.Annotations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrRecordConfiguration : IEntityTypeConfiguration<EmrRecord>
{
    public void Configure(EntityTypeBuilder<EmrRecord> builder)
    {
        builder.ToTable("Records", Schemas.ElectronicRecords);
        builder.Property(record => record.Name).HasMaxLength(100).IsRequired();
        builder.Property(record => record.BreakdownCode).HasMaxLength(50).IsRequired();
        builder.Property(record => record.CreatedBy).HasMaxLength(256).IsRequired();
        builder.Property(record => record.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(record => record.EmrHeaderId);
        builder.HasMany(record => record.Values).WithOne().HasForeignKey(value => value.EmrRecordId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(record => record.Values).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(record => record.Signatures).WithOne().HasForeignKey(signature => signature.EmrRecordId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(record => record.Signatures).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrFieldValueConfiguration : IEntityTypeConfiguration<EmrFieldValue>
{
    public void Configure(EntityTypeBuilder<EmrFieldValue> builder)
    {
        builder.ToTable("FieldValues", Schemas.ElectronicRecords);
        builder.Property(value => value.FieldName).HasMaxLength(100).IsRequired();
        builder.Property(value => value.Value).HasMaxLength(2000);
        builder.Property(value => value.FieldType).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(value => new { value.EmrRecordId, value.FieldName }).IsUnique();
        builder.HasMany(value => value.Changes).WithOne().HasForeignKey(change => change.EmrFieldValueId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(value => value.Changes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class EmrFieldValueChangeConfiguration : IEntityTypeConfiguration<EmrFieldValueChange>
{
    public void Configure(EntityTypeBuilder<EmrFieldValueChange> builder)
    {
        builder.ToTable("FieldValueChanges", Schemas.ElectronicRecords);
        builder.Property(change => change.OldValue).HasMaxLength(2000);
        builder.Property(change => change.NewValue).HasMaxLength(2000);
        builder.Property(change => change.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(change => change.ChangedBy).HasMaxLength(256).IsRequired();
    }
}

internal sealed class EmrSignatureConfiguration : IEntityTypeConfiguration<EmrSignature>
{
    public void Configure(EntityTypeBuilder<EmrSignature> builder)
    {
        builder.ToTable("Signatures", Schemas.ElectronicRecords);
        builder.Property(signature => signature.StepCode).HasMaxLength(50).IsRequired();
        builder.Property(signature => signature.SignatureClass).HasMaxLength(50).IsRequired();
        builder.Property(signature => signature.RoleName).HasMaxLength(100).IsRequired();
        builder.Property(signature => signature.Reason).HasMaxLength(500);
        builder.Property(signature => signature.SignerUserName).HasMaxLength(256);
        builder.Property(signature => signature.Comment).HasMaxLength(1000);
        builder.Property(signature => signature.RecordDigest).HasMaxLength(100);
        builder.Property(signature => signature.PreviousSignatureHash).HasMaxLength(100);
        builder.Property(signature => signature.SignatureHash).HasMaxLength(100);
        builder.Property(signature => signature.CancelledBy).HasMaxLength(256);
        builder.Property(signature => signature.Timeline).HasConversion<string>().HasMaxLength(20);
        builder.Property(signature => signature.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(signature => signature.BlocksProduction);
        builder.Ignore(signature => signature.BlocksClosing);
        builder.Ignore(signature => signature.IsIntact);
        builder.Ignore(signature => signature.Manifest);
        builder.HasIndex(signature => new { signature.RoleName, signature.Status });
    }
}

internal sealed class EmrAnnotationConfiguration : IEntityTypeConfiguration<EmrAnnotation>
{
    public void Configure(EntityTypeBuilder<EmrAnnotation> builder)
    {
        builder.ToTable("Annotations", Schemas.ElectronicRecords);
        builder.Property(annotation => annotation.Text).HasMaxLength(1500).IsRequired();
        builder.Property(annotation => annotation.CreatedBy).HasMaxLength(256).IsRequired();
        builder.Property(annotation => annotation.Kind).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(annotation => annotation.EmrHeaderId);
    }
}
