namespace MES.Application.Organization;

public sealed record WorkingContextUnitDto(Guid Id, string Code, string Name, Guid? ParentId);

/// <summary>
/// The company, plant and factory the user picked, and what they may pick from (limited by their roles).
/// Nothing picked at a level means "all that I am allowed to see".
/// </summary>
public sealed record WorkingContextDto(
    Guid? CompanyId,
    Guid? PlantId,
    Guid? FactoryId,
    bool IsRestrictedByRole,
    IReadOnlyList<WorkingContextUnitDto> Companies,
    IReadOnlyList<WorkingContextUnitDto> Plants,
    IReadOnlyList<WorkingContextUnitDto> Factories);

public sealed record SetWorkingContextRequest(Guid? CompanyId, Guid? PlantId, Guid? FactoryId);

public interface IWorkingContextService
{
    Task<WorkingContextDto> GetAsync(CancellationToken cancellationToken = default);

    Task<WorkingContextDto> SetAsync(SetWorkingContextRequest request, CancellationToken cancellationToken = default);
}
