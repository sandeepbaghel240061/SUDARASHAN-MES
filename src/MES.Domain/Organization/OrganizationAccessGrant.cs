using MES.Domain.Common;

namespace MES.Domain.Organization;

/// <summary>Whether a grant belongs to a role (everyone holding the role) or to one user.</summary>
public enum OrganizationAccessSubjectKind
{
    Role = 1,
    User = 2,
}

/// <summary>
/// Lets a role or a user see (and, with the manage permission, change) one organization unit and everything
/// under it. A subject without any grant is not restricted. Users who hold the "view all organization"
/// permission, such as administrators, always see everything.
/// </summary>
public class OrganizationAccessGrant : Entity
{
    private OrganizationAccessGrant() { }

    public OrganizationAccessGrant(
        Guid tenantId,
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        OrganizationLevel level,
        Guid unitId)
    {
        TenantId = tenantId;
        SubjectKind = subjectKind;
        SubjectId = subjectId;
        Level = level;
        UnitId = unitId;
    }

    public Guid TenantId { get; private set; }
    public OrganizationAccessSubjectKind SubjectKind { get; private set; }
    public Guid SubjectId { get; private set; }
    public OrganizationLevel Level { get; private set; }
    public Guid UnitId { get; private set; }
}

/// <summary>
/// The company, plant or factory a user has picked in the header selector. Every screen then shows and saves
/// data only for that part of the organization (within what the user's roles allow). Nothing picked means all
/// the user is allowed to see.
/// </summary>
public class UserWorkingContext : Entity
{
    private UserWorkingContext() { }

    public UserWorkingContext(Guid tenantId, Guid userId)
    {
        TenantId = tenantId;
        UserId = userId;
    }

    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public Guid? PlantId { get; private set; }
    public Guid? FactoryId { get; private set; }

    public void Select(Guid? companyId, Guid? plantId, Guid? factoryId)
    {
        CompanyId = companyId;
        PlantId = plantId;
        FactoryId = factoryId;
    }
}
