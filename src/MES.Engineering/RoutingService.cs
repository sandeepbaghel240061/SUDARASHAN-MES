using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Engineering;
using MES.Domain.MasterData;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

public interface IRoutingService
{
    Task<PagedResult<RoutingSummaryDto>> ListAsync(
        PageRequest page,
        Guid? productId = null,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RoutingDto> CreateAsync(RoutingRequest request, CancellationToken cancellationToken = default);
    Task<RoutingDto> UpdateAsync(Guid id, RoutingRequest request, CancellationToken cancellationToken = default);
    Task<RoutingDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> GetRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> AddRevisionAsync(
        Guid routingId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> EditRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> SubmitRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> ApproveRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> RejectRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default);

    Task<RoutingDto> ObsoleteRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> AddOperationAsync(
        Guid routingId,
        Guid revisionId,
        RoutingOperationRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> UpdateOperationAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        RoutingOperationRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> RemoveOperationAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> AddLinkAsync(
        Guid routingId,
        Guid revisionId,
        LinkRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> RemoveLinkAsync(
        Guid routingId,
        Guid revisionId,
        Guid linkId,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> AddToolAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        ToolRequirementRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> RemoveToolAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        Guid requirementId,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> AddCheckpointAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        CheckpointRequest request,
        CancellationToken cancellationToken = default);

    Task<RoutingRevisionDetailDto> RemoveCheckpointAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        Guid checkpointId,
        CancellationToken cancellationToken = default);

    Task<RoutingScheduleDto> ScheduleAsync(
        Guid routingId,
        Guid revisionId,
        decimal quantity,
        CancellationToken cancellationToken = default);

    Task<RoutingSelectionDto> SelectAsync(
        RoutingSelectionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Routing management: routings scoped to product, plant, line, work center, variant and lot size; controlled
/// revisions; operations with work-center, machine, resource, labour, tool and quality-checkpoint requirements;
/// precedence links for parallel operations; lead-time calculation; and conditional routing selection.
/// </summary>
internal sealed class RoutingService(
    EngineeringData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IRoutingService
{
    private IApplicationDbContext Db => data.Db;

    public async Task<PagedResult<RoutingSummaryDto>> ListAsync(
        PageRequest page,
        Guid? productId = null,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var routingQuery = Db.Routings.AsNoTracking();
        if (productId is { } productIdValue)
        {
            routingQuery = routingQuery.Where(routing => routing.ProductId == productIdValue);
        }
        if (!page.IncludeInactive)
        {
            routingQuery = routingQuery.Where(routing => routing.IsActive);
        }
        var rows = from routing in routingQuery
                   join product in Db.Products on routing.ProductId equals product.Id
                   join plant in Db.Plants on routing.PlantId equals plant.Id into plants
                   from otherPlant in plants.DefaultIfEmpty()
                   join productionLine in Db.ProductionLines on routing.ProductionLineId equals productionLine.Id into productionLines
                   from otherProductionLine in productionLines.DefaultIfEmpty()
                   join workCenter in Db.WorkCenters on routing.WorkCenterId equals workCenter.Id into workCenters
                   from otherWorkCenter in workCenters.DefaultIfEmpty()
                   select new
                   {
                       Routing = routing,
                       ProductCode = product.Code,
                       ProductName = product.Name,
                       PlantCode = otherPlant != null ? otherPlant.Code : null,
                       LineCode = otherProductionLine != null ? otherProductionLine.Code : null,
                       WcCode = otherWorkCenter != null ? otherWorkCenter.Code : null
                   };
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            rows = rows.Where(row => EF.Functions.Like(row.Routing.Code, pattern, "\\")
                || EF.Functions.Like(row.ProductCode, pattern, "\\")
                || EF.Functions.Like(row.Routing.Name.ToUpper(), pattern, "\\"));
        }
        var total = await rows.CountAsync(cancellationToken);
        var pageRows = await rows
            .OrderBy(row => row.Routing.Code)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);
        var ids = pageRows.Select(pageRow => pageRow.Routing.Id).ToList();
        var revisions = await Db.Routings
            .AsNoTracking()
            .Where(routing => ids.Contains(routing.Id))
            .SelectMany(routing => routing.Revisions)
            .ToListAsync(cancellationToken);
        var variantIds = pageRows
            .Where(pageRow => pageRow.Routing.ProductVariantId != null)
            .Select(pageRow => pageRow.Routing.ProductVariantId!.Value)
            .ToList();
        var variants = variantIds.Count == 0 ? [] : await Db.Products
            .AsNoTracking()
            .SelectMany(product => product.Variants)
            .Where(productVariant => variantIds.Contains(productVariant.Id))
            .ToDictionaryAsync(
                productVariant => productVariant.Id,
                productVariant => productVariant.Code,
                cancellationToken);
        var now = clock.UtcNow;
        return new PagedResult<RoutingSummaryDto>(pageRows.Select(pageRow =>
        {
            var revisionsOfRouting = revisions
                .Where(routingRevision => routingRevision.RoutingId == pageRow.Routing.Id)
                .ToList();
            var open = revisionsOfRouting.FirstOrDefault(
                routingRevision => routingRevision.Status is RevisionStatus.Draft or RevisionStatus.InReview);
            return new RoutingSummaryDto(
                pageRow.Routing.Id,
                pageRow.Routing.Code,
                pageRow.Routing.Name,
                pageRow.Routing.ProductId,
                pageRow.ProductCode,
                pageRow.Routing.Type,
                pageRow.Routing.Alternative,
                pageRow.PlantCode,
                pageRow.LineCode,
                pageRow.WcCode,
                pageRow.Routing.ProductVariantId is { } productVariantId
                    ? variants.GetValueOrDefault(productVariantId)
                    : null,
                pageRow.Routing.IsActive,
                RevisionRules.EffectiveAt(revisionsOfRouting, now)?.RevisionCode,
                open?.RevisionCode,
                open?.Status);
        }).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<RoutingDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        return await MapAsync(await data.LoadRoutingAsync(id, cancellationToken, tracking: false), cancellationToken);
    }

    public async Task<RoutingDto> CreateAsync(RoutingRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        await ValidateScopeAsync(request, cancellationToken);
        var routing = new Routing(
            request.Code,
            request.ProductId,
            request.Type,
            request.Alternative,
            request.Name,
            request.Description,
            ScopeOf(request));
        if (await Db.Routings.AnyAsync(existingRouting => existingRouting.Code == routing.Code, cancellationToken))
        {
            throw new ConflictException($"Routing {routing.Code} already exists.");
        }
        routing.AddRevision("A", "Initial revision", null, null);
        Db.Routings.Add(routing);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(routing, cancellationToken);
    }

    public async Task<RoutingDto> UpdateAsync(
        Guid id,
        RoutingRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var routing = await data.LoadRoutingAsync(id, cancellationToken);
        if (request.Version is { } version)
        {
            Db.ExpectVersion(routing, version);
        }
        if (request.ProductId != routing.ProductId || request.Type != routing.Type)
        {
            throw new ValidationFailedException(
                nameof(request.ProductId),
                "The product and type of a routing cannot be changed. Create a new routing instead.");
        }
        await ValidateScopeAsync(request, cancellationToken);
        routing.Update(request.Name, request.Description, request.Alternative, ScopeOf(request));
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(routing, cancellationToken);
    }

    public async Task<RoutingDto> SetActiveAsync(Guid id, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var routing = await data.LoadRoutingAsync(id, cancellationToken);
        if (active)
        {
            routing.Activate();
        }
        else
        {
            routing.Deactivate();
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(routing, cancellationToken);
    }

    // ---- revisions --------------------------------------------------------------------------------

    public async Task<RoutingRevisionDetailDto> GetRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var routing = await data.LoadRoutingAsync(routingId, cancellationToken, tracking: false);
        return await MapRevisionAsync(routing, routing.GetRevision(revisionId), cancellationToken);
    }

    public Task<RoutingDto> AddRevisionAsync(
        Guid routingId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Manage, routing =>
            {
                var copyFrom = request.CopyFromRevisionId ?? routing.Revisions
                    .Where(routingRevision => routingRevision.Status != RevisionStatus.Rejected)
                    .OrderByDescending(routingRevision => routingRevision.CreatedAtUtc)
                    .Select(routingRevision => (Guid?)routingRevision.Id)
                    .FirstOrDefault();
                var revision = routing.AddRevision(
                    request.RevisionCode,
                    request.ChangeDescription,
                    request.EffectiveFrom,
                    copyFrom);
                return $"Revision {revision.RevisionCode} created";
            }, cancellationToken);
    }

    public Task<RoutingDto> EditRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringRevisionRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Manage, routing => {
            routing.GetRevision(revisionId).Edit(request.ChangeDescription, request.EffectiveFrom);
            return null;
        }, cancellationToken);
    }

    public Task<RoutingDto> SubmitRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Manage, routing =>
            {
                var revision = routing.GetRevision(revisionId);
                var errors = RoutingNetwork
                    .Validate(revision)
                    .Where(validationIssue => validationIssue.Severity == IssueSeverity.Error)
                    .ToList();
                if (errors.Count > 0)
                {
                    throw new ConflictException("The revision has validation errors: " + string.Join(
                        " ",
                        errors.Select(validationIssue => validationIssue.Message)));
                }
                revision.Submit(guard.ActorName, clock.UtcNow);
                return $"Revision {revision.RevisionCode} submitted for review";
            }, cancellationToken);
    }

    public Task<RoutingDto> ApproveRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
            {
                routing.ReleaseRevision(revisionId, guard.ActorName, clock.UtcNow, review.Comment);
                return $"Revision {routing.GetRevision(revisionId).RevisionCode} approved and released";
            }, cancellationToken);
    }

    public Task<RoutingDto> RejectRevisionAsync(
        Guid routingId,
        Guid revisionId,
        EngineeringReviewRequest review,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
            {
                var revision = routing.GetRevision(revisionId);
                revision.Reject(guard.ActorName, clock.UtcNow, review.Comment ?? "");
                return $"Revision {revision.RevisionCode} rejected";
            }, cancellationToken);
    }

    public Task<RoutingDto> ObsoleteRevisionAsync(
        Guid routingId,
        Guid revisionId,
        CancellationToken cancellationToken = default)
    {
        return MutateAsync(routingId, Permissions.Engineering.Approve, routing =>
            {
                var revision = routing.GetRevision(revisionId);
                revision.MakeObsolete(clock.UtcNow);
                return $"Revision {revision.RevisionCode} made obsolete";
            }, cancellationToken);
    }

    // ---- operations -------------------------------------------------------------------------------

    public async Task<RoutingRevisionDetailDto> AddOperationAsync(
        Guid routingId,
        Guid revisionId,
        RoutingOperationRequest request,
        CancellationToken cancellationToken = default)
    {
        var routingOperationData = await OperationDataAsync(request, cancellationToken);
        return await MutateRevisionAsync(
            routingId,
            revisionId,
            revision => revision.AddOperation(routingOperationData),
            cancellationToken);
    }

    public async Task<RoutingRevisionDetailDto> UpdateOperationAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        RoutingOperationRequest request,
        CancellationToken cancellationToken = default)
    {
        var routingOperationData = await OperationDataAsync(request, cancellationToken);
        return await MutateRevisionAsync(
            routingId,
            revisionId,
            revision => revision.UpdateOperation(operationId, routingOperationData),
            cancellationToken);
    }

    public Task<RoutingRevisionDetailDto> RemoveOperationAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        return MutateRevisionAsync(
            routingId,
            revisionId,
            revision => revision.RemoveOperation(operationId),
            cancellationToken);
    }

    public Task<RoutingRevisionDetailDto> AddLinkAsync(
        Guid routingId,
        Guid revisionId,
        LinkRequest request,
        CancellationToken cancellationToken = default)
    {
        return MutateRevisionAsync(
            routingId,
            revisionId,
            revision => revision.AddLink(request.PredecessorNumber, request.SuccessorNumber),
            cancellationToken);
    }

    public Task<RoutingRevisionDetailDto> RemoveLinkAsync(
        Guid routingId,
        Guid revisionId,
        Guid linkId,
        CancellationToken cancellationToken = default)
    {
        return MutateRevisionAsync(routingId, revisionId, revision => revision.RemoveLink(linkId), cancellationToken);
    }

    public async Task<RoutingRevisionDetailDto> AddToolAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        ToolRequirementRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ToolId is { } toolId && !await Db.Tools.AnyAsync(tool => tool.Id == toolId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.ToolId), "Tool not found.");
        }
        return await MutateRevisionAsync(routingId, revisionId, revision => {
            revision.EnsureEditable();
            revision
                .GetOperation(operationId)
                .AddTool(request.ToolId, request.ToolType, request.Quantity, request.Notes);
        }, cancellationToken);
    }

    public Task<RoutingRevisionDetailDto> RemoveToolAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        Guid requirementId,
        CancellationToken cancellationToken = default)
    {
        return MutateRevisionAsync(routingId, revisionId, revision => {
            revision.EnsureEditable();
            revision.GetOperation(operationId).RemoveTool(requirementId);
        }, cancellationToken);
    }

    public async Task<RoutingRevisionDetailDto> AddCheckpointAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        CheckpointRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.UomId is { } uomId
            && !await Db.UnitsOfMeasure.AnyAsync(unitOfMeasure => unitOfMeasure.Id == uomId, cancellationToken))
        {
            throw new ValidationFailedException(nameof(request.UomId), "Unit of measure not found.");
        }
        var qualityCheckpointData = new QualityCheckpointData(
            request.Sequence,
            request.Characteristic,
            request.Type,
            request.NominalValue,
            request.LowerLimit,
            request.UpperLimit,
            request.UomId,
            request.SamplingRule,
            request.IsMandatory,
            request.BlocksCompletion,
            request.Instructions);
        return await MutateRevisionAsync(routingId, revisionId, revision => {
            revision.EnsureEditable();
            revision.GetOperation(operationId).AddCheckpoint(qualityCheckpointData);
        }, cancellationToken);
    }

    public Task<RoutingRevisionDetailDto> RemoveCheckpointAsync(
        Guid routingId,
        Guid revisionId,
        Guid operationId,
        Guid checkpointId,
        CancellationToken cancellationToken = default)
    {
        return MutateRevisionAsync(routingId, revisionId, revision => {
            revision.EnsureEditable();
            revision.GetOperation(operationId).RemoveCheckpoint(checkpointId);
        }, cancellationToken);
    }

    // ---- analysis ---------------------------------------------------------------------------------

    public async Task<RoutingScheduleDto> ScheduleAsync(
        Guid routingId,
        Guid revisionId,
        decimal quantity,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var routing = await data.LoadRoutingAsync(routingId, cancellationToken, tracking: false);
        var routingSchedule = RoutingNetwork.Schedule(routing.GetRevision(revisionId), quantity);
        return new RoutingScheduleDto(
            routing.Id,
            revisionId,
            routingSchedule.Quantity,
            routingSchedule.LeadTimeSeconds,
            routingSchedule.TotalWorkSeconds,
            routingSchedule.LaborSeconds,
            routingSchedule.BottleneckCycleSecondsPerUnit,
            routingSchedule.BottleneckOperation,
            routingSchedule.Operations);
    }

    public async Task<RoutingSelectionDto> SelectAsync(
        RoutingSelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Read, cancellationToken);
        var routings = await data
            .RoutingsWithOperations(false)
            .Where(routing => routing.ProductId == request.ProductId)
            .ToListAsync(cancellationToken);
        var criteria = new RoutingSelectionCriteria(
            request.ProductId,
            request.At ?? clock.UtcNow,
            request.PlantId,
            request.ProductionLineId,
            request.WorkCenterId,
            request.ProductVariantId,
            request.Quantity,
            request.Type);
        var ranked = RoutingSelector.Rank(routings, criteria).ToList();
        var candidates = ranked
            .Select(candidate => new RoutingCandidateDto(
                candidate.Routing.Id,
                candidate.Routing.Code,
                candidate.Routing.Type,
                candidate.Routing.Alternative,
                candidate.Revision.RevisionCode,
                candidate.Score))
            .ToList();
        if (ranked.Count == 0)
        {
            return new RoutingSelectionDto(
                null,
                null,
                null,
                null,
                routings.Count == 0
                ? "The product has no routings."
                : "No active routing with a revision effective at that date matches the plant, line, work center, variant and quantity.",
                candidates);
        }
        var best = ranked[0];
        var why = $"Routing {best.Routing.Code} rev {best.Revision.RevisionCode} was chosen: " + (best.Score == 0
            ? "it is valid for every plant"
            : "it has the most specific matching scope")
                  + (ranked.Count > 1 ? $", ahead of {ranked.Count - 1} other candidate(s)." : ".");
        return new RoutingSelectionDto(
            best.Routing.Id,
            best.Routing.Code,
            best.Revision.Id,
            best.Revision.RevisionCode,
            why,
            candidates);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private static RoutingScope ScopeOf(RoutingRequest routingRequest)
    {
        return new(
            routingRequest.PlantId,
            routingRequest.ProductionLineId,
            routingRequest.WorkCenterId,
            routingRequest.ProductVariantId,
            routingRequest.MinLotSize,
            routingRequest.MaxLotSize);
    }

    private async Task ValidateScopeAsync(RoutingRequest routingRequest, CancellationToken cancellationToken)
    {
        var product = await Db.Products
            .AsNoTracking()
            .Include(existingProduct => existingProduct.Variants)
            .FirstOrDefaultAsync(existingProduct => existingProduct.Id == routingRequest.ProductId, cancellationToken)
                      ?? throw new ValidationFailedException(nameof(routingRequest.ProductId), "Product not found.");
        if (routingRequest.ProductVariantId is { } productVariantId
            && product.Variants.All(productVariant => productVariant.Id != productVariantId))
        {
            throw new ValidationFailedException(
                nameof(routingRequest.ProductVariantId),
                "The variant does not belong to the product.");
        }
        if (routingRequest.PlantId is { } plant
            && !await Db.Plants.AnyAsync(existingPlant => existingPlant.Id == plant, cancellationToken))
        {
            throw new ValidationFailedException(nameof(routingRequest.PlantId), "Plant not found.");
        }
        if (routingRequest.ProductionLineId is { } line)
        {
            var plantOfLine = await (from productionLine in Db.ProductionLines
                                     join productionArea in Db.ProductionAreas on productionLine.ProductionAreaId equals productionArea.Id
                                     join factory in Db.Factories on productionArea.FactoryId equals factory.Id
                                     where productionLine.Id == line
                                     select (Guid?)factory.PlantId).FirstOrDefaultAsync(cancellationToken);
            if (plantOfLine is null)
            {
                throw new ValidationFailedException(
                    nameof(routingRequest.ProductionLineId),
                    "Production line not found.");
            }
            if (plantOfLine != routingRequest.PlantId)
            {
                throw new ValidationFailedException(
                    nameof(routingRequest.ProductionLineId),
                    "The production line is not in the selected plant.");
            }
        }
        if (routingRequest.WorkCenterId is { } workCenterId
            && !await Db.WorkCenters.AnyAsync(
                workCenter => workCenter.Id == workCenterId
                    && workCenter.ProductionLineId == routingRequest.ProductionLineId,
                cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(routingRequest.WorkCenterId),
                "The work center is not on the selected production line.");
        }
    }

    private async Task<RoutingOperationData> OperationDataAsync(
        RoutingOperationRequest routingOperationRequest,
        CancellationToken cancellationToken)
    {
        OperationDefinition? master = null;
        if (routingOperationRequest.OperationDefinitionId is { } operationDefinitionId)
        {
            master = await Db.Operations
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    operationDefinition => operationDefinition.Id == operationDefinitionId,
                    cancellationToken)
                ?? throw new ValidationFailedException(
                    nameof(routingOperationRequest.OperationDefinitionId),
                    "Operation master not found.");
        }
        var workCenterId = routingOperationRequest.WorkCenterId ?? master?.DefaultWorkCenterId;
        if (workCenterId is { } workCenterIdValue
            && !await Db.WorkCenters.AnyAsync(workCenter => workCenter.Id == workCenterIdValue, cancellationToken))
        {
            throw new ValidationFailedException(nameof(routingOperationRequest.WorkCenterId), "Work center not found.");
        }
        if (routingOperationRequest.MachineId is { } machineId)
        {
            var machineWorkCenter = await Db.Machines
                .Where(machine => machine.Id == machineId)
                .Select(machine => (Guid?)machine.WorkCenterId)
                .FirstOrDefaultAsync(cancellationToken)
                            ?? throw new ValidationFailedException(
                                nameof(routingOperationRequest.MachineId),
                                "Machine not found.");
            if (workCenterId is not null && machineWorkCenter != workCenterId)
            {
                throw new ValidationFailedException(
                    nameof(routingOperationRequest.MachineId),
                    "The machine does not belong to the selected work center.");
            }
            workCenterId ??= machineWorkCenter;
        }
        if (routingOperationRequest.ResourceId is { } result
            && !await Db.Resources.AnyAsync(
                manufacturingResource => manufacturingResource.Id == result && manufacturingResource.IsActive,
                cancellationToken))
        {
            throw new ValidationFailedException(
                nameof(routingOperationRequest.ResourceId),
                "Select an active resource.");
        }
        if (!string.IsNullOrWhiteSpace(routingOperationRequest.DocumentCode))
        {
            // The linked SOP must be a controlled document that is not obsolete.
            var documentCode = routingOperationRequest.DocumentCode.Trim().ToUpperInvariant();
            if (!await Db.ControlledDocuments.AnyAsync(
                    controlledDocument => controlledDocument.Code == documentCode && !controlledDocument.IsObsolete,
                    cancellationToken))
            {
                throw new ValidationFailedException(
                    nameof(routingOperationRequest.DocumentCode),
                    $"Document {documentCode} does not exist or is obsolete. Create and approve it in Document control first.");
            }
        }
        var name = routingOperationRequest.Name
            ?? master?.Name
            ?? throw new ValidationFailedException(nameof(routingOperationRequest.Name), "Operation name is required.");
        return new RoutingOperationData(
            routingOperationRequest.OperationNumber,
            name,
            routingOperationRequest.Type ?? master?.Type ?? OperationType.Assembly,
            routingOperationRequest.OperationDefinitionId,
            routingOperationRequest.Description ?? master?.Description,
            workCenterId,
            routingOperationRequest.MachineId,
            routingOperationRequest.ResourceId,
            routingOperationRequest.SetupTimeSeconds ?? master?.SetupTimeSeconds ?? 0,
            routingOperationRequest.CycleTimeSeconds ?? master?.CycleTimeSeconds ?? 60,
            routingOperationRequest.TeardownTimeSeconds,
            routingOperationRequest.BaseQuantity,
            routingOperationRequest.TaktTimeSeconds,
            routingOperationRequest.LaborCount,
            routingOperationRequest.SkillCode,
            routingOperationRequest.IsReportingPoint,
            routingOperationRequest.WorkInstructions,
            routingOperationRequest.DocumentCode);
    }

    private async Task<RoutingDto> MutateAsync(
        Guid routingId,
        string permission,
        Func<Routing, string?> action,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(permission, cancellationToken);
        var routing = await data.LoadRoutingAsync(routingId, cancellationToken);
        var businessEvent = action(routing);
        if (businessEvent is not null)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(Routing),
                routing.Id.ToString(),
                $"Routing {routing.Code}: {businessEvent}");
        }
        await Db.SaveChangesAsync(cancellationToken);
        return await MapAsync(routing, cancellationToken);
    }

    private async Task<RoutingRevisionDetailDto> MutateRevisionAsync(
        Guid routingId,
        Guid revisionId,
        Action<RoutingRevision> action,
        CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Engineering.Manage, cancellationToken);
        var routing = await data.LoadRoutingAsync(routingId, cancellationToken);
        var revision = routing.GetRevision(revisionId);
        action(revision);
        await Db.SaveChangesAsync(cancellationToken);
        return await MapRevisionAsync(routing, revision, cancellationToken);
    }

    private async Task<RoutingDto> MapAsync(Routing routing, CancellationToken cancellationToken)
    {
        var product = await Db.Products
            .AsNoTracking()
            .Where(existingProduct => existingProduct.Id == routing.ProductId)
            .Select(existingProduct => new { existingProduct.Code, existingProduct.Name })
            .FirstAsync(cancellationToken);
        var changeOrderNumbers = await data.ChangeOrderNumbersAsync(
            routing.Revisions.Select(routingRevision => routingRevision.ChangeOrderId),
            cancellationToken);
        return new RoutingDto(
            routing.Id,
            routing.Code,
            routing.Name,
            routing.Description,
            routing.ProductId,
            product.Code,
            product.Name,
            routing.Type,
            routing.Alternative,
            routing.PlantId,
            routing.ProductionLineId,
            routing.WorkCenterId,
            routing.ProductVariantId,
            routing.MinLotSize,
            routing.MaxLotSize,
            routing.IsActive,
            routing.Revisions
                .OrderBy(routingRevision => routingRevision.CreatedAtUtc)
                .ThenBy(routingRevision => routingRevision.RevisionCode)
                .Select(routingRevision => BomService.MapRevision(routingRevision, changeOrderNumbers))
                .ToList(),
            routing.Version);
    }

    private async Task<RoutingRevisionDetailDto> MapRevisionAsync(
        Routing routing,
        RoutingRevision revision,
        CancellationToken cancellationToken)
    {
        var operations = revision.Operations.ToList();
        var workCenterIds = operations
            .Where(routingOperation => routingOperation.WorkCenterId != null)
            .Select(routingOperation => routingOperation.WorkCenterId!.Value)
            .Distinct()
            .ToList();
        var machineIds = operations
            .Where(routingOperation => routingOperation.MachineId != null)
            .Select(routingOperation => routingOperation.MachineId!.Value)
            .Distinct()
            .ToList();
        var resourceIds = operations
            .Where(routingOperation => routingOperation.ResourceId != null)
            .Select(routingOperation => routingOperation.ResourceId!.Value)
            .Distinct()
            .ToList();
        var definitionIds = operations
            .Where(routingOperation => routingOperation.OperationDefinitionId != null)
            .Select(routingOperation => routingOperation.OperationDefinitionId!.Value)
            .Distinct()
            .ToList();
        var toolIds = operations
            .SelectMany(routingOperation => routingOperation.Tools)
            .Where(operationToolRequirement => operationToolRequirement.ToolId != null)
            .Select(operationToolRequirement => operationToolRequirement.ToolId!.Value)
            .Distinct()
            .ToList();
        var workCenterCodes = await Db.WorkCenters
            .AsNoTracking()
            .Where(workCenter => workCenterIds.Contains(workCenter.Id))
            .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken);
        var machines = await Db.Machines
            .AsNoTracking()
            .Where(machine => machineIds.Contains(machine.Id))
            .ToDictionaryAsync(machine => machine.Id, machine => machine.Code, cancellationToken);
        var resources = await Db.Resources
            .AsNoTracking()
            .Where(manufacturingResource => resourceIds.Contains(manufacturingResource.Id))
            .ToDictionaryAsync(
                manufacturingResource => manufacturingResource.Id,
                manufacturingResource => manufacturingResource.Code,
                cancellationToken);
        var definitions = await Db.Operations
            .AsNoTracking()
            .Where(operationDefinition => definitionIds.Contains(operationDefinition.Id))
            .ToDictionaryAsync(
                operationDefinition => operationDefinition.Id,
                operationDefinition => operationDefinition.Code,
                cancellationToken);
        var tools = await Db.Tools
            .AsNoTracking()
            .Where(tool => toolIds.Contains(tool.Id))
            .ToDictionaryAsync(tool => tool.Id, tool => tool.Code, cancellationToken);
        var unitCodes = await data.UomCodesAsync(cancellationToken);
        var predecessors = RoutingNetwork.Predecessors(revision);

        // BOM-to-routing integration: components mapped to operations on the BOM in effect for this routing's scope.
        var boms = await data
            .BomsWithItems(false)
            .Where(bom => bom.ProductId == routing.ProductId)
            .ToListAsync(cancellationToken);
        var bomPick = BomSelector.Select(
            boms,
            BomUsage.Manufacturing,
            routing.PlantId,
            routing.ProductVariantId,
            clock.UtcNow);
        var bomItems = bomPick?.Revision.Items.ToList() ?? [];
        var materials = await data.MaterialsAsync(bomItems.Select(bomItem => bomItem.MaterialId), cancellationToken);
        OperationMaterialDto ToMaterial(BomItem bomItem)
        {
            var materialInfo = materials.GetValueOrDefault(bomItem.MaterialId);
            return new OperationMaterialDto(
                bomItem.ItemNumber,
                bomItem.MaterialId,
                materialInfo?.Code ?? "?",
                materialInfo?.Name ?? "Unknown material",
                bomItem.Quantity,
                unitCodes.GetValueOrDefault(bomItem.UomId, "?"),
                bomItem.IsCritical,
                bomItem.IsBackflushed);
        }
        var operationNumbers = operations.Select(routingOperation => routingOperation.OperationNumber).ToHashSet();
        var unmapped = bomItems
            .Where(bomItem => bomItem.Category != BomItemCategory.Phantom
                && (bomItem.OperationNumber is null || !operationNumbers.Contains(bomItem.OperationNumber.Value)))
            .OrderBy(bomItem => bomItem.ItemNumber)
            .Select(ToMaterial)
            .ToList();

        var changeOrderNumbers = await data.ChangeOrderNumbersAsync([revision.ChangeOrderId], cancellationToken);
        var operationDtos = operations
            .OrderBy(routingOperation => routingOperation.OperationNumber)
            .Select(routingOperation => new RoutingOperationDto(
                routingOperation.Id,
                routingOperation.OperationNumber,
                routingOperation.Name,
                routingOperation.Description,
                routingOperation.Type,
                routingOperation.OperationDefinitionId,
                routingOperation.OperationDefinitionId is { } operationDefinitionId
                    ? definitions.GetValueOrDefault(operationDefinitionId)
                    : null,
                routingOperation.WorkCenterId,
                routingOperation.WorkCenterId is { } workCenterId
                    ? workCenterCodes.GetValueOrDefault(workCenterId)
                    : null,
                routingOperation.MachineId,
                routingOperation.MachineId is { } machineId ? machines.GetValueOrDefault(machineId) : null,
                routingOperation.ResourceId,
                routingOperation.ResourceId is { } resourceId ? resources.GetValueOrDefault(resourceId) : null,
                routingOperation.SetupTimeSeconds,
                routingOperation.CycleTimeSeconds,
                routingOperation.TeardownTimeSeconds,
                routingOperation.BaseQuantity,
                routingOperation.TaktTimeSeconds,
                routingOperation.LaborCount,
                routingOperation.SkillCode,
                routingOperation.IsReportingPoint,
                routingOperation.WorkInstructions,
                predecessors.TryGetValue(routingOperation.OperationNumber, out var predecessorNumbers)
                    ? predecessorNumbers.Order().ToList()
                    : [],
                routingOperation.Tools
                    .Select(operationToolRequirement => new OperationToolDto(
                        operationToolRequirement.Id,
                        operationToolRequirement.ToolId,
                        operationToolRequirement.ToolId is { } tenantId ? tools.GetValueOrDefault(tenantId) : null,
                        operationToolRequirement.ToolType,
                        operationToolRequirement.Quantity,
                        operationToolRequirement.Notes))
                    .ToList(),
                routingOperation.Checkpoints
                    .OrderBy(qualityCheckpoint => qualityCheckpoint.Sequence)
                    .Select(qualityCheckpoint => new CheckpointDto(
                        qualityCheckpoint.Id,
                        qualityCheckpoint.Sequence,
                        qualityCheckpoint.Characteristic,
                        qualityCheckpoint.Type,
                        qualityCheckpoint.NominalValue,
                        qualityCheckpoint.LowerLimit,
                        qualityCheckpoint.UpperLimit,
                        qualityCheckpoint.UomId,
                        qualityCheckpoint.UomId is { } uomId ? unitCodes.GetValueOrDefault(uomId) : null,
                        qualityCheckpoint.SamplingRule,
                        qualityCheckpoint.IsMandatory,
                        qualityCheckpoint.BlocksCompletion,
                        qualityCheckpoint.Instructions))
                    .ToList(),
                bomItems
                .Where(bomItem => bomItem.OperationNumber == routingOperation.OperationNumber)
                .OrderBy(bomItem => bomItem.ItemNumber)
                .Select(ToMaterial)
                .ToList(),
                routingOperation.DocumentCode))
            .ToList();

        var issues = RoutingNetwork
            .Validate(revision)
            .Select(validationIssue => new IssueDto(
                validationIssue.Severity,
                validationIssue.ItemNumber,
                validationIssue.Message))
            .ToList();
        var bomLabel = bomPick is { } bomPickValue
            ? $"{bomPickValue.Bom.Usage} BOM {bomPickValue.Bom.Name} rev {bomPickValue.Revision.RevisionCode}"
            : null;
        return new RoutingRevisionDetailDto(
            routing.Id,
            BomService.MapRevision(revision, changeOrderNumbers),
            operationDtos,
            revision.Links
                .OrderBy(operationLink => operationLink.PredecessorNumber)
                .ThenBy(operationLink => operationLink.SuccessorNumber)
                .Select(operationLink => new OperationLinkDto(
                    operationLink.Id,
                    operationLink.PredecessorNumber,
                    operationLink.SuccessorNumber))
                .ToList(),
            issues,
            bomLabel,
            unmapped);
    }
}
