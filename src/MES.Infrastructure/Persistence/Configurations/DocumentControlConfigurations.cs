using MES.Domain.DocumentControl;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- documents schema (controlled documents, revisions, acknowledgements) -------------------------

internal sealed class ControlledDocumentConfiguration : IEntityTypeConfiguration<ControlledDocument>
{
    public void Configure(EntityTypeBuilder<ControlledDocument> builder)
    {
        builder.ToTable("ControlledDocuments", Schemas.Documents);
        Cfg.Auditable(builder);
        builder.Property(document => document.Code).HasMaxLength(50).IsRequired();
        builder.Property(document => document.Title).HasMaxLength(200).IsRequired();
        builder.Property(document => document.Category).HasConversion<string>().HasMaxLength(40);
        builder.Property(document => document.OwnerName).HasMaxLength(256).IsRequired();
        builder.HasMany(document => document.Revisions).WithOne().HasForeignKey(revision => revision.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(document => document.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(document => document.EffectiveRevision);
        builder.Ignore(document => document.NextReviewDueUtc);
        builder.HasIndex("TenantId", nameof(ControlledDocument.Code)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DocumentRevisionConfiguration : IEntityTypeConfiguration<DocumentRevision>
{
    public void Configure(EntityTypeBuilder<DocumentRevision> builder)
    {
        builder.ToTable("DocumentRevisions", Schemas.Documents);
        Cfg.Auditable(builder);
        builder.Property(revision => revision.ContentReference).HasMaxLength(500).IsRequired();
        builder.Property(revision => revision.ChangeSummary).HasMaxLength(1000).IsRequired();
        builder.Property(revision => revision.Author).HasMaxLength(256).IsRequired();
        builder.Property(revision => revision.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(revision => revision.ApprovedBy).HasMaxLength(256);
        builder.Property(revision => revision.RejectionReason).HasMaxLength(1000);
        builder.Property(revision => revision.ObsoleteReason).HasMaxLength(500);
        builder.HasIndex(revision => new { revision.DocumentId, revision.Number }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DocumentAcknowledgementConfiguration : IEntityTypeConfiguration<DocumentAcknowledgement>
{
    public void Configure(EntityTypeBuilder<DocumentAcknowledgement> builder)
    {
        builder.ToTable("DocumentAcknowledgements", Schemas.Documents);
        Cfg.Auditable(builder);
        builder.Property(acknowledgement => acknowledgement.UserName).HasMaxLength(256).IsRequired();
        builder.HasIndex(acknowledgement => new { acknowledgement.RevisionId, acknowledgement.UserName }).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(acknowledgement => acknowledgement.DocumentId);
    }
}
