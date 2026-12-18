using MES.Domain.Common;
using MES.Domain.Organization;

namespace MES.Domain.MasterData;

public enum RevisionStatus
{
    Draft = 1,
    InReview = 2,
    Released = 3,
    Superseded = 4,
    Rejected = 5,
    Obsolete = 6,
}

/// <summary>
/// Product master (aggregate root). Owns its revisions and variants.
/// Only one revision may be Released at a time; releasing a new revision supersedes the previous one.
/// </summary>
public class Product : TenantEntity
{
    private readonly List<ProductRevision> _revisions = [];
    private readonly List<ProductVariant> _variants = [];

    private Product() { }

    public Product(
        string code,
        string name,
        string? description,
        Guid? productFamilyId,
        Guid baseUomId,
        Guid? materialId,
        IndustryType industry)
    {
        Code = Guard.Code(code, "Product code");
        Update(name, description, productFamilyId, baseUomId, materialId, industry);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? ProductFamilyId { get; private set; }
    public Guid BaseUomId { get; private set; }
    /// <summary>The material number that represents this product in inventory (usually a finished good).</summary>
    public Guid? MaterialId { get; private set; }
    public IndustryType Industry { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<ProductRevision> Revisions => _revisions;
    public IReadOnlyCollection<ProductVariant> Variants => _variants;

    public ProductRevision? ReleasedRevision => _revisions.SingleOrDefault(
        productRevision => productRevision.Status == RevisionStatus.Released);

    public void Update(
        string name,
        string? description,
        Guid? productFamilyId,
        Guid baseUomId,
        Guid? materialId,
        IndustryType industry)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        ProductFamilyId = productFamilyId;
        BaseUomId = baseUomId;
        MaterialId = materialId;
        Industry = industry;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    public ProductRevision AddRevision(string revisionCode, string? changeDescription, DateTimeOffset? effectiveFrom)
    {
        var code = Guard.Code(revisionCode, "Revision");
        if (_revisions.Any(productRevision => productRevision.RevisionCode == code))
        {
            throw new DomainException($"Product {Code} already has revision {code}.");
        }
        if (_revisions.Any(
            productRevision => productRevision.Status is RevisionStatus.Draft or RevisionStatus.InReview))
        {
            throw new DomainException($"Product {Code} already has a revision in Draft or In review. Finish it first.");
        }
        var revision = new ProductRevision(Id, code, changeDescription, effectiveFrom);
        _revisions.Add(revision);
        return revision;
    }

    public ProductRevision GetRevision(Guid revisionId)
    {
        return _revisions.FirstOrDefault(productRevision => productRevision.Id == revisionId)
            ?? throw new DomainException("Revision not found on this product.");
    }

    /// <summary>Approve and release a revision. Enforces segregation of duties.</summary>
    public void ReleaseRevision(Guid revisionId, string approver, DateTimeOffset now, string? comment)
    {
        var revision = GetRevision(revisionId);
        var previous = ReleasedRevision;
        revision.Approve(approver, now, comment);
        if (previous is not null && previous.Id != revision.Id)
        {
            previous.Supersede(revision.EffectiveFrom ?? now);
        }
    }

    public ProductVariant AddVariant(string code, string name, string? description, string? attributes)
    {
        var variantCode = Guard.Code(code, "Variant code");
        if (_variants.Any(productVariant => productVariant.Code == variantCode))
        {
            throw new DomainException($"Product {Code} already has variant {variantCode}.");
        }
        var variant = new ProductVariant(Id, variantCode, name, description, attributes);
        _variants.Add(variant);
        return variant;
    }

    public void RemoveVariant(Guid variantId)
    {
        var productVariant = _variants.FirstOrDefault(existingProductVariant => existingProductVariant.Id == variantId)
            ?? throw new DomainException("Variant not found on this product.");
        _variants.Remove(productVariant);
    }
}

/// <summary>
/// A controlled revision of a product definition.
/// Lifecycle: Draft -> InReview -> Released -> Superseded | Obsolete; InReview -> Rejected -> (new revision).
/// </summary>
public class ProductRevision : Entity, IAuditable, IVersioned
{
    private ProductRevision() { }

    internal ProductRevision(
        Guid productId,
        string revisionCode,
        string? changeDescription,
        DateTimeOffset? effectiveFrom)
    {
        ProductId = productId;
        RevisionCode = revisionCode;
        ChangeDescription = Guard.Optional(changeDescription, "Change description", 1000);
        EffectiveFrom = effectiveFrom;
        Status = RevisionStatus.Draft;
    }

    public Guid ProductId { get; private set; }
    public string RevisionCode { get; private set; } = default!;
    public string? ChangeDescription { get; private set; }
    public RevisionStatus Status { get; private set; }
    public DateTimeOffset? EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string? SubmittedBy { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? ReviewComment { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();

    public void Edit(string? changeDescription, DateTimeOffset? effectiveFrom)
    {
        if (Status != RevisionStatus.Draft)
        {
            throw new DomainException($"Revision {RevisionCode} is {Status} and can no longer be edited.");
        }
        ChangeDescription = Guard.Optional(changeDescription, "Change description", 1000);
        EffectiveFrom = effectiveFrom;
    }

    public void Submit(string submitter, DateTimeOffset now)
    {
        if (Status != RevisionStatus.Draft)
        {
            throw new DomainException($"Only Draft revisions can be submitted; {RevisionCode} is {Status}.");
        }
        if (string.IsNullOrWhiteSpace(ChangeDescription))
        {
            throw new DomainException("Describe the change before submitting the revision for review.");
        }
        SubmittedBy = Guard.Required(submitter, "Submitter");
        SubmittedAtUtc = now;
        Status = RevisionStatus.InReview;
    }

    internal void Approve(string approver, DateTimeOffset now, string? comment)
    {
        if (Status != RevisionStatus.InReview)
        {
            throw new DomainException($"Only revisions In review can be released; {RevisionCode} is {Status}.");
        }
        if (string.Equals(approver, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Segregation of duties: the person who submitted a revision cannot approve it.");
        }
        ApprovedBy = approver;
        ApprovedAtUtc = now;
        ReviewComment = Guard.Optional(comment, "Comment", 1000);
        EffectiveFrom ??= now;
        Status = RevisionStatus.Released;
    }

    public void Reject(string reviewer, DateTimeOffset now, string comment)
    {
        if (Status != RevisionStatus.InReview)
        {
            throw new DomainException($"Only revisions In review can be rejected; {RevisionCode} is {Status}.");
        }
        if (string.Equals(reviewer, SubmittedBy, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Segregation of duties: the person who submitted a revision cannot review it.");
        }
        ReviewComment = Guard.Required(comment, "Rejection reason", 1000);
        ApprovedBy = reviewer;
        ApprovedAtUtc = now;
        Status = RevisionStatus.Rejected;
    }

    internal void Supersede(DateTimeOffset effectiveTo)
    {
        Status = RevisionStatus.Superseded;
        EffectiveTo = effectiveTo;
    }

    public void MakeObsolete(DateTimeOffset now)
    {
        if (Status is not (RevisionStatus.Released or RevisionStatus.Superseded))
        {
            throw new DomainException(
                $"Only Released or Superseded revisions can be made obsolete; {RevisionCode} is {Status}.");
        }
        Status = RevisionStatus.Obsolete;
        EffectiveTo ??= now;
    }
}

public class ProductVariant : Entity
{
    private ProductVariant() { }

    internal ProductVariant(Guid productId, string code, string name, string? description, string? attributes)
    {
        ProductId = productId;
        Code = code;
        Update(name, description, attributes);
    }

    public Guid ProductId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>Free-form option attributes, e.g. "Color=Red; Trim=Sport".</summary>
    public string? Attributes { get; private set; }

    public void Update(string name, string? description, string? attributes)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Attributes = Guard.Optional(attributes, "Attributes", 1000);
    }
}
