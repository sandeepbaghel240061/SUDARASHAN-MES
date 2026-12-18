using MES.Application.Abstractions;
using MES.Domain.Inventory;
using MES.Domain.Quality;
using Microsoft.EntityFrameworkCore;

namespace MES.Quality;

/// <summary>
/// Creates inspection lots from inspection plans: copies the plan's characteristics and works out each sample from
/// the characteristic's sampling plan and the lot quantity. Also finds the plan that applies to a receipt.
/// </summary>
internal sealed class InspectionLotFactory(QualityData data)
{
    private IApplicationDbContext Db => data.Db;

    /// <summary>
    /// The released plan of the inspection type for the material. A plan for the supplier wins over a plan for every
    /// supplier, a plan for the plant over a plan for every plant.
    /// </summary>
    public async Task<InspectionPlan?> ApplicablePlanAsync(
        InspectionType inspectionType,
        Guid materialId,
        Guid? plantId,
        Guid? supplierId,
        CancellationToken cancellationToken)
    {
        var candidates = await Db.InspectionPlans
            .AsNoTracking()
            .Include(plan => plan.Characteristics)
            .Where(plan => plan.Status == InspectionPlanStatus.Released
                && plan.MaterialId == materialId
                && plan.InspectionType == inspectionType
                && (plan.PlantId == null || plan.PlantId == plantId)
                && (plan.SupplierId == null || plan.SupplierId == supplierId))
            .ToListAsync(cancellationToken);
        return candidates
            .OrderByDescending(plan => plan.SupplierId is not null)
            .ThenByDescending(plan => plan.PlantId is not null)
            .ThenByDescending(plan => plan.PlanVersion)
            .FirstOrDefault();
    }

    public async Task<InspectionLot> CreateAsync(
        InspectionLotSubject subject,
        InspectionPlan plan,
        string actor,
        CancellationToken cancellationToken)
    {
        if (plan.Status != InspectionPlanStatus.Released)
        {
            throw new Application.Common.ValidationFailedException(
                "inspectionPlanId",
                $"Plan {plan.Code} version {plan.PlanVersion} is {plan.Status}; only a released plan can be used.");
        }
        if (plan.MaterialId != subject.MaterialId)
        {
            throw new Application.Common.ValidationFailedException(
                "inspectionPlanId",
                $"Plan {plan.Code} is for another material.");
        }
        var samplingPlans = await SamplingPlansAsync(plan, cancellationToken);
        var plannedCharacteristics = new List<PlannedCharacteristic>();
        foreach (var characteristic in plan.Characteristics.OrderBy(existing => existing.Sequence))
        {
            var sample = SampleFor(characteristic.SamplingPlanId, samplingPlans, subject.LotQuantity);
            plannedCharacteristics.Add(new PlannedCharacteristic(characteristic.Id, characteristic.ToData(), sample));
        }
        var number = await data.NextInspectionLotNumberAsync(cancellationToken);
        var inspectionLot = new InspectionLot(
            number,
            subject,
            plan.Id,
            plan.Code,
            plan.PlanVersion,
            plannedCharacteristics,
            data.Now,
            actor);
        Db.InspectionLots.Add(inspectionLot);
        return inspectionLot;
    }

    /// <summary>Recalculates the samples of an inspection lot that has no result yet after more quantity arrived.</summary>
    public async Task AddQuantityAsync(InspectionLot inspectionLot, decimal quantity, CancellationToken cancellationToken)
    {
        var characteristicIds = inspectionLot.Results
            .Where(result => result.InspectionCharacteristicId is not null)
            .Select(result => result.InspectionCharacteristicId!.Value)
            .ToList();
        var samplingPlanIdsByCharacteristic = await Db.InspectionPlans
            .AsNoTracking()
            .SelectMany(plan => plan.Characteristics)
            .Where(characteristic => characteristicIds.Contains(characteristic.Id))
            .ToDictionaryAsync(
                characteristic => characteristic.Id,
                characteristic => characteristic.SamplingPlanId,
                cancellationToken);
        var samplingPlanIds = samplingPlanIdsByCharacteristic.Values
            .Where(samplingPlanId => samplingPlanId is not null)
            .Select(samplingPlanId => samplingPlanId!.Value)
            .Distinct()
            .ToList();
        var samplingPlans = await Db.SamplingPlans
            .AsNoTracking()
            .Include(samplingPlan => samplingPlan.Rows)
            .Where(samplingPlan => samplingPlanIds.Contains(samplingPlan.Id))
            .ToDictionaryAsync(samplingPlan => samplingPlan.Id, cancellationToken);
        var newQuantity = inspectionLot.LotQuantity + quantity;
        inspectionLot.AddLotQuantity(quantity, result =>
        {
            Guid? samplingPlanId = null;
            if (result.InspectionCharacteristicId is { } characteristicId)
            {
                samplingPlanId = samplingPlanIdsByCharacteristic.GetValueOrDefault(characteristicId);
            }
            return SampleFor(samplingPlanId, samplingPlans, newQuantity);
        });
    }

    /// <summary>The inspection type a receipt of this lot origin needs.</summary>
    public static InspectionType InspectionTypeFor(LotOrigin origin)
    {
        if (origin == LotOrigin.Produced)
        {
            return InspectionType.Final;
        }
        return InspectionType.Incoming;
    }

    private async Task<Dictionary<Guid, SamplingPlan>> SamplingPlansAsync(InspectionPlan plan, CancellationToken cancellationToken)
    {
        var samplingPlanIds = plan.Characteristics
            .Where(characteristic => characteristic.SamplingPlanId is not null)
            .Select(characteristic => characteristic.SamplingPlanId!.Value)
            .Distinct()
            .ToList();
        return await Db.SamplingPlans
            .AsNoTracking()
            .Include(samplingPlan => samplingPlan.Rows)
            .Where(samplingPlan => samplingPlanIds.Contains(samplingPlan.Id))
            .ToDictionaryAsync(samplingPlan => samplingPlan.Id, cancellationToken);
    }

    /// <summary>Without a sampling plan one unit is inspected and no defect is accepted.</summary>
    private static SampleSpecification SampleFor(
        Guid? samplingPlanId,
        IReadOnlyDictionary<Guid, SamplingPlan> samplingPlans,
        decimal lotQuantity)
    {
        if (samplingPlanId is { } id && samplingPlans.TryGetValue(id, out var samplingPlan))
        {
            return samplingPlan.Determine(lotQuantity);
        }
        return new SampleSpecification(1, 0);
    }
}

/// <summary>
/// Creates an incoming or final inspection lot when a lot is received into quarantine and a released inspection plan
/// applies (called by the inventory module before it saves the receipt).
/// </summary>
internal sealed class InspectionRequests(
    QualityData data,
    InspectionLotFactory factory,
    ICurrentUser currentUser) : IQualityInspectionRequests
{
    public async Task LotReceivedAsync(LotReceipt receipt, CancellationToken cancellationToken = default)
    {
        var lot = receipt.Lot;
        if (lot.Status != LotStatus.Quarantine)
        {
            return;
        }
        var inspectionType = InspectionLotFactory.InspectionTypeFor(lot.Origin);
        var plan = await factory.ApplicablePlanAsync(
            inspectionType,
            lot.MaterialId,
            receipt.PlantId,
            receipt.SupplierId ?? lot.SupplierId,
            cancellationToken);
        if (plan is null)
        {
            return;
        }
        // A further delivery of a lot whose inspection has not started is added to that inspection lot.
        var waitingInspectionLot = await data.Db.InspectionLots
            .Include(inspectionLot => inspectionLot.Results)
            .FirstOrDefaultAsync(
                inspectionLot => inspectionLot.MaterialLotId == lot.Id
                    && inspectionLot.InspectionType == inspectionType
                    && inspectionLot.Status == InspectionLotStatus.Open,
                cancellationToken);
        if (waitingInspectionLot is not null)
        {
            await factory.AddQuantityAsync(waitingInspectionLot, receipt.BaseQuantity, cancellationToken);
            return;
        }
        var materialUnitId = await data.Db.Materials
            .AsNoTracking()
            .Where(material => material.Id == lot.MaterialId)
            .Select(material => (Guid?)material.BaseUomId)
            .FirstOrDefaultAsync(cancellationToken);
        var subject = new InspectionLotSubject(
            inspectionType,
            lot.MaterialId,
            receipt.PlantId,
            lot.Id,
            receipt.ProductionOrderId ?? lot.ProductionOrderId,
            receipt.SupplierId ?? lot.SupplierId,
            receipt.BaseQuantity,
            materialUnitId,
            receipt.Reference);
        await factory.CreateAsync(subject, plan, currentUser.UserName ?? "system", cancellationToken);
    }
}
