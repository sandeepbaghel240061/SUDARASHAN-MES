using MES.Domain.Organization;

namespace MES.Application.Organization;

public sealed record OrganizationAccessUnitDto(OrganizationLevel Level, Guid UnitId, string Code, string Name);

public sealed record OrganizationAccessUnitRef(OrganizationLevel Level, Guid UnitId);

public sealed record SetOrganizationAccessRequest(IReadOnlyList<OrganizationAccessUnitRef> Units);

/// <summary>What the signed-in user can see of the organization, for a notice on the screen.</summary>
public sealed record MyOrganizationAccessDto(bool IsRestricted, IReadOnlyList<OrganizationAccessUnitDto> GrantedUnits);

/// <summary>Chooses which organization units a role or a user can see. No units means no restriction.</summary>
public interface IOrganizationAccessService
{
    Task<IReadOnlyList<OrganizationAccessUnitDto>> ListAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationAccessUnitDto>> SetAsync(
        OrganizationAccessSubjectKind subjectKind,
        Guid subjectId,
        SetOrganizationAccessRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Every organization unit, to choose from when giving access.</summary>
    Task<IReadOnlyList<OrganizationAccessUnitDto>> ListAllUnitsAsync(CancellationToken cancellationToken = default);

    Task<MyOrganizationAccessDto> GetMineAsync(CancellationToken cancellationToken = default);
}
