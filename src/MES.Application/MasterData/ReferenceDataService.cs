using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.MasterData;

public enum PartnerKind { Supplier, Customer }

/// <summary>Product families, suppliers, customers, operators, tools and operation definitions.</summary>
public interface IReferenceDataService
{
    Task<PagedResult<ProductFamilyDto>> ListFamiliesAsync(
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<ProductFamilyDto> SaveFamilyAsync(
        Guid? id,
        ProductFamilyRequest request,
        CancellationToken cancellationToken = default);

    Task SetFamilyActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<PagedResult<PartnerDto>> ListPartnersAsync(
        PartnerKind kind,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<PartnerDto> SavePartnerAsync(
        PartnerKind kind,
        Guid? id,
        PartnerRequest request,
        CancellationToken cancellationToken = default);

    Task SetPartnerActiveAsync(PartnerKind kind, Guid id, bool active, CancellationToken cancellationToken = default);

    Task<PartnerDto> SetSupplierApprovalAsync(
        Guid id,
        SupplierApprovalStatus status,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OperatorDto>> ListOperatorsAsync(PageRequest page, CancellationToken cancellationToken = default);

    Task<OperatorDto> SaveOperatorAsync(
        Guid? id,
        OperatorRequest request,
        CancellationToken cancellationToken = default);

    Task SetOperatorActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<PagedResult<ToolDto>> ListToolsAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<ToolDto> SaveToolAsync(Guid? id, ToolRequest request, CancellationToken cancellationToken = default);
    Task<ToolDto> SetToolStatusAsync(Guid id, ToolStatus status, CancellationToken cancellationToken = default);

    Task<PagedResult<OperationDto>> ListOperationsAsync(
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<OperationDto> SaveOperationAsync(
        Guid? id,
        OperationRequest request,
        CancellationToken cancellationToken = default);

    Task SetOperationActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);
}

internal sealed class ReferenceDataService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IClock clock) : IReferenceDataService
{
    // ---- product families -----------------------------------------------------------------------

    public async Task<PagedResult<ProductFamilyDto>> ListFamiliesAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var productFamilyQuery = dbContext.ProductFamilies.AsNoTracking();
        if (!page.IncludeInactive)
        {
            productFamilyQuery = productFamilyQuery.Where(productFamily => productFamily.IsActive);
        }
        if (Search(page) is { } searchPattern)
        {
            productFamilyQuery = productFamilyQuery.Where(productFamily => EF.Functions.Like(
                productFamily.Code,
                searchPattern,
                "\\")
                || EF.Functions.Like(productFamily.Name.ToUpper(), searchPattern, "\\"));
        }
        return await productFamilyQuery
            .OrderBy(productFamily => productFamily.Code)
            .Select(productFamily => new ProductFamilyDto(
                productFamily.Id,
                productFamily.Code,
                productFamily.Name,
                productFamily.Description,
                productFamily.Industry,
                productFamily.IsActive,
                productFamily.Version))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<ProductFamilyDto> SaveFamilyAsync(
        Guid? id,
        ProductFamilyRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        ProductFamily productFamily;
        if (id is null)
        {
            productFamily = new ProductFamily(request.Code, request.Name, request.Description, request.Industry);
            if (await dbContext.ProductFamilies.AnyAsync(
                existingProductFamily => existingProductFamily.Code == productFamily.Code,
                cancellationToken))
            {
                throw new ConflictException($"Product family {productFamily.Code} already exists.");
            }
            dbContext.ProductFamilies.Add(productFamily);
        }
        else
        {
            productFamily = await dbContext.ProductFamilies.FirstOrDefaultAsync(
                existingProductFamily => existingProductFamily.Id == id,
                cancellationToken)
                ?? throw new NotFoundException("Product family", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(productFamily, version);
            }
            productFamily.Update(request.Name, request.Description, request.Industry);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ProductFamilyDto(
            productFamily.Id,
            productFamily.Code,
            productFamily.Name,
            productFamily.Description,
            productFamily.Industry,
            productFamily.IsActive,
            productFamily.Version);
    }

    public async Task SetFamilyActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var productFamily = await dbContext.ProductFamilies.FirstOrDefaultAsync(
            existingProductFamily => existingProductFamily.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Product family", id);
        if (active)
        {
            productFamily.Activate();
        }
        else
        {
            productFamily.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // ---- suppliers / customers ------------------------------------------------------------------

    private IQueryable<BusinessPartner> Partners(PartnerKind kind)
    {
        return kind == PartnerKind.Supplier ? dbContext.Suppliers : dbContext.Customers;
    }

    public async Task<PagedResult<PartnerDto>> ListPartnersAsync(
        PartnerKind kind,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var businessPartnerQuery = Partners(kind).AsNoTracking();
        if (!page.IncludeInactive)
        {
            businessPartnerQuery = businessPartnerQuery.Where(businessPartner => businessPartner.IsActive);
        }
        if (Search(page) is { } searchPattern)
        {
            businessPartnerQuery = businessPartnerQuery.Where(businessPartner => EF.Functions.Like(
                businessPartner.Code,
                searchPattern,
                "\\")
                || EF.Functions.Like(businessPartner.Name.ToUpper(), searchPattern, "\\"));
        }
        var result = await businessPartnerQuery
            .OrderBy(businessPartner => businessPartner.Code)
            .ToPagedAsync(page, cancellationToken);
        return new PagedResult<PartnerDto>(
            result.Items.Select(Map).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    public async Task<PartnerDto> SavePartnerAsync(
        PartnerKind kind,
        Guid? id,
        PartnerRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        BusinessPartner partner;
        if (id is null)
        {
            if (kind == PartnerKind.Supplier)
            {
                var supplier = new Supplier(
                    request.Code,
                    request.Name,
                    request.ContactName,
                    request.Email,
                    request.Phone,
                    request.CountryCode,
                    request.ErpReference);
                if (await dbContext.Suppliers.AnyAsync(
                    existingSupplier => existingSupplier.Code == supplier.Code,
                    cancellationToken))
                {
                    throw new ConflictException($"Supplier {supplier.Code} already exists.");
                }
                dbContext.Suppliers.Add(supplier);
                partner = supplier;
            }
            else
            {
                var customer = new Customer(
                    request.Code,
                    request.Name,
                    request.ContactName,
                    request.Email,
                    request.Phone,
                    request.CountryCode,
                    request.ErpReference);
                if (await dbContext.Customers.AnyAsync(
                    existingCustomer => existingCustomer.Code == customer.Code,
                    cancellationToken))
                {
                    throw new ConflictException($"Customer {customer.Code} already exists.");
                }
                dbContext.Customers.Add(customer);
                partner = customer;
            }
        }
        else
        {
            partner = await Partners(kind).FirstOrDefaultAsync(
                businessPartner => businessPartner.Id == id,
                cancellationToken)
                ?? throw new NotFoundException(kind.ToString(), id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(partner, version);
            }
            switch (partner)
            {
                case Supplier supplier: supplier.Update(
                    request.Name,
                    request.ContactName,
                    request.Email,
                    request.Phone,
                    request.CountryCode,
                    request.ErpReference);
                break;
                case Customer customer: customer.Update(
                    request.Name,
                    request.ContactName,
                    request.Email,
                    request.Phone,
                    request.CountryCode,
                    request.ErpReference);
                break;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(partner);
    }

    public async Task SetPartnerActiveAsync(
        PartnerKind kind,
        Guid id,
        bool active,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var partner = await Partners(kind).FirstOrDefaultAsync(
            businessPartner => businessPartner.Id == id,
            cancellationToken)
            ?? throw new NotFoundException(kind.ToString(), id);
        if (active)
        {
            partner.Activate();
        }
        else
        {
            partner.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PartnerDto> SetSupplierApprovalAsync(
        Guid id,
        SupplierApprovalStatus status,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Approve, cancellationToken);
        var supplier = await dbContext.Suppliers.FirstOrDefaultAsync(
            existingSupplier => existingSupplier.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Supplier", id);
        supplier.SetApprovalStatus(status);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(supplier);
    }

    private static PartnerDto Map(BusinessPartner businessPartner)
    {
        return new(
            businessPartner.Id,
            businessPartner.Code,
            businessPartner.Name,
            businessPartner.ContactName,
            businessPartner.Email,
            businessPartner.Phone,
            businessPartner.CountryCode,
            businessPartner.ErpReference,
            businessPartner.IsActive,
            (businessPartner as Supplier)?.ApprovalStatus,
            businessPartner.Version);
    }

    // ---- operators ------------------------------------------------------------------------------

    public async Task<PagedResult<OperatorDto>> ListOperatorsAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var operatorQuery = dbContext.Operators.AsNoTracking();
        if (!page.IncludeInactive)
        {
            operatorQuery = operatorQuery.Where(@operator => @operator.IsActive);
        }
        if (Search(page) is { } searchPattern)
        {
            operatorQuery = operatorQuery.Where(@operator => EF.Functions.Like(
                @operator.EmployeeNumber,
                searchPattern,
                "\\")
                || EF.Functions.Like(@operator.LastName.ToUpper(), searchPattern, "\\")
                || EF.Functions.Like(@operator.FirstName.ToUpper(), searchPattern, "\\"));
        }
        return await operatorQuery
            .OrderBy(@operator => @operator.EmployeeNumber)
            .Select(@operator => new OperatorDto(
                @operator.Id,
                @operator.EmployeeNumber,
                @operator.FirstName,
                @operator.LastName,
                @operator.PlantId,
                @operator.BadgeId,
                @operator.UserId,
                @operator.IsActive,
                @operator.Version))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<OperatorDto> SaveOperatorAsync(
        Guid? id,
        OperatorRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        if (request.PlantId is { } plantId
            && !await dbContext.Plants.AnyAsync(plant => plant.Id == plantId, cancellationToken))
        {
            throw new NotFoundException("Plant", plantId);
        }
        if (!string.IsNullOrWhiteSpace(request.BadgeId)
            && await dbContext.Operators.AnyAsync(
                @operator => @operator.BadgeId == request.BadgeId.Trim() && @operator.Id != id,
                cancellationToken))
        {
            throw new ConflictException($"Badge {request.BadgeId} is already assigned to another operator.");
        }
        Operator otherOperator;
        if (id is null)
        {
            otherOperator = new Operator(
                request.EmployeeNumber,
                request.FirstName,
                request.LastName,
                request.PlantId,
                request.BadgeId,
                request.UserId);
            if (await dbContext.Operators.AnyAsync(
                @operator => @operator.EmployeeNumber == otherOperator.EmployeeNumber,
                cancellationToken))
            {
                throw new ConflictException($"Operator {otherOperator.EmployeeNumber} already exists.");
            }
            dbContext.Operators.Add(otherOperator);
        }
        else
        {
            otherOperator = await dbContext.Operators.FirstOrDefaultAsync(
                @operator => @operator.Id == id,
                cancellationToken)
                ?? throw new NotFoundException("Operator", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(otherOperator, version);
            }
            otherOperator.Update(request.FirstName, request.LastName, request.PlantId, request.BadgeId, request.UserId);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new OperatorDto(
            otherOperator.Id,
            otherOperator.EmployeeNumber,
            otherOperator.FirstName,
            otherOperator.LastName,
            otherOperator.PlantId,
            otherOperator.BadgeId,
            otherOperator.UserId,
            otherOperator.IsActive,
            otherOperator.Version);
    }

    public async Task SetOperatorActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var @operator = await dbContext.Operators.FirstOrDefaultAsync(
            existingOperator => existingOperator.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Operator", id);
        if (active)
        {
            @operator.Activate();
        }
        else
        {
            @operator.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // ---- tools ----------------------------------------------------------------------------------

    public async Task<PagedResult<ToolDto>> ListToolsAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var toolQuery = dbContext.Tools.AsNoTracking();
        if (!page.IncludeInactive)
        {
            toolQuery = toolQuery.Where(tool => tool.Status != ToolStatus.Retired);
        }
        if (Search(page) is { } searchPattern)
        {
            toolQuery = toolQuery.Where(tool => EF.Functions.Like(tool.Code, searchPattern, "\\")
                || EF.Functions.Like(tool.Name.ToUpper(), searchPattern, "\\"));
        }
        var result = await toolQuery.OrderBy(tool => tool.Code).ToPagedAsync(page, cancellationToken);
        return new PagedResult<ToolDto>(
            result.Items.Select(Map).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    public async Task<ToolDto> SaveToolAsync(
        Guid? id,
        ToolRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        Tool tool;
        if (id is null)
        {
            tool = new Tool(
                request.Code,
                request.Name,
                request.ToolType,
                request.SerialNumber,
                request.PlantId,
                request.CalibrationDueOn);
            if (await dbContext.Tools.AnyAsync(existingTool => existingTool.Code == tool.Code, cancellationToken))
            {
                throw new ConflictException($"Tool {tool.Code} already exists.");
            }
            dbContext.Tools.Add(tool);
        }
        else
        {
            tool = await dbContext.Tools.FirstOrDefaultAsync(existingTool => existingTool.Id == id, cancellationToken)
                ?? throw new NotFoundException("Tool", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(tool, version);
            }
            tool.Update(
                request.Name,
                request.ToolType,
                request.SerialNumber,
                request.PlantId,
                request.CalibrationDueOn);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(tool);
    }

    public async Task<ToolDto> SetToolStatusAsync(
        Guid id,
        ToolStatus status,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var tool = await dbContext.Tools.FirstOrDefaultAsync(existingTool => existingTool.Id == id, cancellationToken)
            ?? throw new NotFoundException("Tool", id);
        tool.ChangeStatus(status);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(tool);
    }

    private ToolDto Map(Tool tool)
    {
        return new(
            tool.Id,
            tool.Code,
            tool.Name,
            tool.ToolType,
            tool.SerialNumber,
            tool.PlantId,
            tool.CalibrationDueOn,
            tool.Status,
            tool.IsCalibrationOverdue(DateOnly.FromDateTime(clock.UtcNow.UtcDateTime)),
            tool.Version);
    }

    // ---- operation definitions ------------------------------------------------------------------

    public async Task<PagedResult<OperationDto>> ListOperationsAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Read, cancellationToken);
        var operationDefinitionQuery = dbContext.Operations.AsNoTracking();
        if (!page.IncludeInactive)
        {
            operationDefinitionQuery = operationDefinitionQuery.Where(
                operationDefinition => operationDefinition.IsActive);
        }
        if (Search(page) is { } searchPattern)
        {
            operationDefinitionQuery = operationDefinitionQuery.Where(operationDefinition => EF.Functions.Like(
                operationDefinition.Code,
                searchPattern,
                "\\")
                || EF.Functions.Like(operationDefinition.Name.ToUpper(), searchPattern, "\\"));
        }
        return await operationDefinitionQuery
            .OrderBy(operationDefinition => operationDefinition.Code)
            .Select(operationDefinition => new OperationDto(
                operationDefinition.Id,
                operationDefinition.Code,
                operationDefinition.Name,
                operationDefinition.Description,
                operationDefinition.Type,
                operationDefinition.SetupTimeSeconds,
                operationDefinition.CycleTimeSeconds,
                operationDefinition.DefaultWorkCenterId,
                operationDefinition.RequiresQualityCheck,
                operationDefinition.IsActive,
                operationDefinition.Version))
            .ToPagedAsync(page, cancellationToken);
    }

    public async Task<OperationDto> SaveOperationAsync(
        Guid? id,
        OperationRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        if (request.DefaultWorkCenterId is { } workCenterId
            && !await dbContext.WorkCenters.AnyAsync(workCenter => workCenter.Id == workCenterId, cancellationToken))
        {
            throw new NotFoundException("Work center", workCenterId);
        }
        OperationDefinition operationDefinition;
        if (id is null)
        {
            operationDefinition = new OperationDefinition(
                request.Code,
                request.Name,
                request.Description,
                request.Type,
                request.SetupTimeSeconds,
                request.CycleTimeSeconds,
                request.DefaultWorkCenterId,
                request.RequiresQualityCheck);
            if (await dbContext.Operations.AnyAsync(
                existingOperationDefinition => existingOperationDefinition.Code == operationDefinition.Code,
                cancellationToken))
            {
                throw new ConflictException($"Operation {operationDefinition.Code} already exists.");
            }
            dbContext.Operations.Add(operationDefinition);
        }
        else
        {
            operationDefinition = await dbContext.Operations.FirstOrDefaultAsync(
                existingOperationDefinition => existingOperationDefinition.Id == id,
                cancellationToken)
                ?? throw new NotFoundException("Operation", id);
            if (request.Version is { } version)
            {
                dbContext.ExpectVersion(operationDefinition, version);
            }
            operationDefinition.Update(
                request.Name,
                request.Description,
                request.Type,
                request.SetupTimeSeconds,
                request.CycleTimeSeconds,
                request.DefaultWorkCenterId,
                request.RequiresQualityCheck);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new OperationDto(
            operationDefinition.Id,
            operationDefinition.Code,
            operationDefinition.Name,
            operationDefinition.Description,
            operationDefinition.Type,
            operationDefinition.SetupTimeSeconds,
            operationDefinition.CycleTimeSeconds,
            operationDefinition.DefaultWorkCenterId,
            operationDefinition.RequiresQualityCheck,
            operationDefinition.IsActive,
            operationDefinition.Version);
    }

    public async Task SetOperationActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.MasterData.Manage, cancellationToken);
        var operationDefinition = await dbContext.Operations.FirstOrDefaultAsync(
            existingOperationDefinition => existingOperationDefinition.Id == id,
            cancellationToken)
            ?? throw new NotFoundException("Operation", id);
        if (active)
        {
            operationDefinition.Activate();
        }
        else
        {
            operationDefinition.Deactivate();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string? Search(PageRequest page)
    {
        return string.IsNullOrWhiteSpace(page.Search) ? null : QueryExtensions.LikePattern(page.Search);
    }
}
