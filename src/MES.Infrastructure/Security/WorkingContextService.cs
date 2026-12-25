using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.Organization;
using MES.Domain.Organization;
using MES.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Security;

/// <summary>Remembers, per user, the company, plant and factory picked in the header.</summary>
internal sealed class WorkingContextService(MesDbContext dbContext, ICurrentUser currentUser) : IWorkingContextService
{
    private Guid Tenant => currentUser.TenantId ?? throw new UnauthenticatedException();
    private Guid User => currentUser.UserId ?? throw new UnauthenticatedException();

    public async Task<WorkingContextDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var selection = await dbContext.UserWorkingContexts
            .AsNoTracking()
            .FirstOrDefaultAsync(context => context.TenantId == Tenant && context.UserId == User, cancellationToken);
        return Build(selection?.CompanyId, selection?.PlantId, selection?.FactoryId);
    }

    public async Task<WorkingContextDto> SetAsync(
        SetWorkingContextRequest request,
        CancellationToken cancellationToken = default)
    {
        var allowed = Build(null, null, null);
        var companyId = request.CompanyId;
        var plantId = request.PlantId;
        var factoryId = request.FactoryId;

        if (factoryId is { } pickedFactoryId)
        {
            var factory = allowed.Factories.FirstOrDefault(unit => unit.Id == pickedFactoryId)
                ?? throw new ValidationFailedException(nameof(request.FactoryId), "That factory is not available to you.");
            plantId ??= factory.ParentId;
            if (factory.ParentId != plantId)
            {
                throw new ValidationFailedException(nameof(request.FactoryId), "The factory does not belong to the chosen plant.");
            }
        }
        if (plantId is { } pickedPlantId)
        {
            var plant = allowed.Plants.FirstOrDefault(unit => unit.Id == pickedPlantId)
                ?? throw new ValidationFailedException(nameof(request.PlantId), "That plant is not available to you.");
            companyId ??= plant.ParentId;
            if (plant.ParentId != companyId)
            {
                throw new ValidationFailedException(nameof(request.PlantId), "The plant does not belong to the chosen company.");
            }
        }
        if (companyId is { } pickedCompanyId && allowed.Companies.All(unit => unit.Id != pickedCompanyId))
        {
            throw new ValidationFailedException(nameof(request.CompanyId), "That company is not available to you.");
        }

        var selection = await dbContext.UserWorkingContexts
            .FirstOrDefaultAsync(context => context.TenantId == Tenant && context.UserId == User, cancellationToken);
        if (selection is null)
        {
            selection = new UserWorkingContext(Tenant, User);
            dbContext.UserWorkingContexts.Add(selection);
        }
        selection.Select(companyId, plantId, factoryId);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Build(companyId, plantId, factoryId);
    }

    private WorkingContextDto Build(Guid? companyId, Guid? plantId, Guid? factoryId)
    {
        var roleScope = dbContext.OrganizationFilter.RoleScope;
        var rows = dbContext.AllOrganizationUnits(Tenant)
            .Where(row => row.IsActive && roleScope.CanSee(row.Id))
            .ToList();
        List<WorkingContextUnitDto> Pick(OrganizationLevel level) => rows
            .Where(row => row.Level == level)
            .OrderBy(row => row.Code)
            .Select(row => new WorkingContextUnitDto(row.Id, row.Code, row.Name, row.ParentId))
            .ToList();
        return new WorkingContextDto(
            companyId,
            plantId,
            factoryId,
            roleScope.IsRestricted,
            Pick(OrganizationLevel.Company),
            Pick(OrganizationLevel.Plant),
            Pick(OrganizationLevel.Factory));
    }
}
