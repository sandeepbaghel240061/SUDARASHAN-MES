using MES.Domain.Common;

namespace MES.Domain.Workforce;

/// <summary>How well an operator masters a skill (the skill matrix level).</summary>
public enum QualificationLevel
{
    /// <summary>In training: may only work under supervision, not alone on an operation that requires the skill.</summary>
    Trainee = 1,
    /// <summary>May perform the work alone.</summary>
    Qualified = 2,
    /// <summary>Experienced: may also handle deviations and set-ups.</summary>
    Expert = 3,
    /// <summary>May train and qualify others.</summary>
    Trainer = 4,
}

public enum QualificationStatus
{
    Active = 1,
    Revoked = 2,
}

/// <summary>
/// A skill, certification or authorization an operator may need, for example "WELD-MIG" or "TORQUE-CRIT". Routing
/// operations name the skill they need (skill code); once the skill is defined here and active, production refuses
/// to start or report such an operation for an operator without a valid qualification.
/// </summary>
public class Skill : TenantEntity
{
    private Skill() { }

    public Skill(string code, string name, string? category, string? description, bool requiresCertificate, int? validityMonths)
    {
        Code = Guard.Code(code, "Skill code");
        IsActive = true;
        Update(name, category, description, requiresCertificate, validityMonths);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Category { get; private set; }
    public string? Description { get; private set; }
    /// <summary>A qualification needs a certificate number (external certification, for example a welding licence).</summary>
    public bool RequiresCertificate { get; private set; }
    /// <summary>How long a qualification is valid before it must be renewed; null: no expiry.</summary>
    public int? ValidityMonths { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? category, string? description, bool requiresCertificate, int? validityMonths)
    {
        if (validityMonths is { } months && months <= 0)
        {
            throw new DomainException("The validity must be at least one month.");
        }
        Name = Guard.Required(name, "Name");
        Category = Guard.Optional(category, "Category", 100);
        Description = Guard.Optional(description, "Description", 1000);
        RequiresCertificate = requiresCertificate;
        ValidityMonths = validityMonths;
    }

    public void SetActive(bool active)
    {
        IsActive = active;
    }
}

/// <summary>Values of a qualification grant or renewal.</summary>
public sealed record QualificationData(
    QualificationLevel Level,
    DateOnly QualifiedOn,
    DateOnly? ValidUntil,
    string? CertificateNumber,
    string? TrainingReference,
    Guid? WorkCenterId,
    string? Notes);

/// <summary>
/// One cell of the skill matrix: an operator's qualification for a skill, with its level, validity, certificate and
/// training record. A qualification can be limited to one work center (workstation authorization). Only Qualified
/// and higher levels allow the operator to work alone; an expired or revoked qualification allows nothing.
/// </summary>
public class OperatorQualification : TenantEntity
{
    private OperatorQualification() { }

    public OperatorQualification(Guid operatorId, Skill skill, QualificationData qualificationData, DateTimeOffset now, string grantedBy)
    {
        OperatorId = operatorId;
        SkillId = skill.Id;
        Status = QualificationStatus.Active;
        Apply(skill, qualificationData, now, grantedBy);
    }

    public Guid OperatorId { get; private set; }
    public Guid SkillId { get; private set; }
    public QualificationLevel Level { get; private set; }
    public QualificationStatus Status { get; private set; }
    public DateOnly QualifiedOn { get; private set; }
    public DateOnly? ValidUntil { get; private set; }
    public string? CertificateNumber { get; private set; }
    public string? TrainingReference { get; private set; }
    /// <summary>When set, the qualification only applies at this work center.</summary>
    public Guid? WorkCenterId { get; private set; }
    public string? Notes { get; private set; }
    public string GrantedBy { get; private set; } = default!;
    public DateTimeOffset GrantedAtUtc { get; private set; }
    public string? RevokedBy { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokeReason { get; private set; }

    public bool IsExpired(DateOnly today) => ValidUntil is { } validUntil && validUntil < today;

    /// <summary>True when the operator may perform work needing the skill alone, at the given work center.</summary>
    public bool AllowsWork(DateOnly today, Guid? workCenterId)
    {
        if (Status != QualificationStatus.Active || IsExpired(today) || Level < QualificationLevel.Qualified)
        {
            return false;
        }
        return WorkCenterId is null || WorkCenterId == workCenterId;
    }

    /// <summary>Renews or changes the qualification (new level, new validity, new certificate).</summary>
    public void Renew(Skill skill, QualificationData qualificationData, DateTimeOffset now, string grantedBy)
    {
        if (skill.Id != SkillId)
        {
            throw new DomainException("The qualification belongs to another skill.");
        }
        Status = QualificationStatus.Active;
        RevokedBy = null;
        RevokedAtUtc = null;
        RevokeReason = null;
        Apply(skill, qualificationData, now, grantedBy);
    }

    public void Revoke(string reason, DateTimeOffset now, string actor)
    {
        if (Status == QualificationStatus.Revoked)
        {
            throw new DomainException("The qualification is already revoked.");
        }
        RevokeReason = Guard.Required(reason, "Reason", 500);
        RevokedAtUtc = now;
        RevokedBy = actor;
        Status = QualificationStatus.Revoked;
    }

    private void Apply(Skill skill, QualificationData qualificationData, DateTimeOffset now, string grantedBy)
    {
        if (!skill.IsActive)
        {
            throw new DomainException($"Skill {skill.Code} is inactive.");
        }
        if (skill.RequiresCertificate && string.IsNullOrWhiteSpace(qualificationData.CertificateNumber))
        {
            throw new DomainException($"Skill {skill.Code} needs a certificate number.");
        }
        var validUntil = qualificationData.ValidUntil;
        if (validUntil is null && skill.ValidityMonths is { } validityMonths)
        {
            validUntil = qualificationData.QualifiedOn.AddMonths(validityMonths);
        }
        if (validUntil is { } validUntilDate && validUntilDate < qualificationData.QualifiedOn)
        {
            throw new DomainException("A qualification cannot expire before it was granted.");
        }
        Level = qualificationData.Level;
        QualifiedOn = qualificationData.QualifiedOn;
        ValidUntil = validUntil;
        CertificateNumber = Guard.Optional(qualificationData.CertificateNumber, "Certificate number", 100);
        TrainingReference = Guard.Optional(qualificationData.TrainingReference, "Training reference", 200);
        WorkCenterId = qualificationData.WorkCenterId;
        Notes = Guard.Optional(qualificationData.Notes, "Notes", 1000);
        GrantedBy = Guard.Required(grantedBy, "Granted by", 256);
        GrantedAtUtc = now;
    }
}
