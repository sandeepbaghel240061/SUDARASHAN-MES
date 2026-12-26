using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Energy;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Energy;

public interface IEnergyService
{
    Task<EnergyMeterDto> CreateMeterAsync(CreateEnergyMeterRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<EnergyMeterDto>> ListMetersAsync(PageRequest page, EnergyMeterFilter filter, CancellationToken cancellationToken = default);
    Task<EnergyMeterDto> DeactivateMeterAsync(Guid meterId, CancellationToken cancellationToken = default);
    Task<EnergyReadingDto> RecordReadingAsync(Guid meterId, RecordEnergyReadingRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<EnergyReadingDto>> ListReadingsAsync(Guid meterId, PageRequest page, CancellationToken cancellationToken = default);
    Task<EmissionFactorDto> SetEmissionFactorAsync(SetEmissionFactorRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmissionFactorDto>> ListEmissionFactorsAsync(CancellationToken cancellationToken = default);
    Task<EnergySummaryDto> SummaryAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
}

internal sealed class EnergyService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IEnergyService
{
    public async Task<EnergyMeterDto> CreateMeterAsync(CreateEnergyMeterRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Manage, cancellationToken);
        var meter = new EnergyMeter(request.Code, request.Name, request.EnergyType, request.UomCode, request.EquipmentCode, request.ProductionLineCode);
        if (await db.EnergyMeters.AnyAsync(existing => existing.Code == meter.Code, cancellationToken))
        {
            throw new ConflictException($"Energy meter {meter.Code} already exists.");
        }
        db.EnergyMeters.Add(meter);
        audit.Record(AuditAction.BusinessEvent, nameof(EnergyMeter), meter.Id.ToString(), $"Energy meter {meter.Code} created");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(meter);
    }

    public async Task<PagedResult<EnergyMeterDto>> ListMetersAsync(PageRequest page, EnergyMeterFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Read, cancellationToken);
        var meters = db.EnergyMeters.AsNoTracking();
        if (filter.EnergyType is { } energyType)
        {
            meters = meters.Where(meter => meter.EnergyType == energyType);
        }
        if (filter.IsActive is { } isActive)
        {
            meters = meters.Where(meter => meter.IsActive == isActive);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            meters = meters.Where(meter => EF.Functions.Like(meter.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(meter.Name.ToUpper(), pattern, "\\"));
        }
        var total = await meters.CountAsync(cancellationToken);
        var pageOfMeters = await meters.OrderBy(meter => meter.Code).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<EnergyMeterDto>(pageOfMeters.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<EnergyMeterDto> DeactivateMeterAsync(Guid meterId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Manage, cancellationToken);
        var meter = await LoadMeterAsync(meterId, cancellationToken);
        meter.Deactivate();
        audit.Record(AuditAction.BusinessEvent, nameof(EnergyMeter), meter.Id.ToString(), $"Energy meter {meter.Code} deactivated");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(meter);
    }

    public async Task<EnergyReadingDto> RecordReadingAsync(Guid meterId, RecordEnergyReadingRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Record, cancellationToken);
        var meter = await LoadMeterAsync(meterId, cancellationToken);
        var reading = meter.RecordReading(request.ReadingValue, request.ReadingAtUtc ?? clock.UtcNow, request.MeterWasReplaced, request.ProductionOrderNumber, guard.ActorName);
        db.EnergyReadings.Add(reading);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(reading, meter.Code);
    }

    public async Task<PagedResult<EnergyReadingDto>> ListReadingsAsync(Guid meterId, PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Read, cancellationToken);
        var meter = await db.EnergyMeters.AsNoTracking().FirstOrDefaultAsync(existing => existing.Id == meterId, cancellationToken)
            ?? throw new NotFoundException("EnergyMeter", meterId);
        var readings = db.EnergyReadings.AsNoTracking().Where(reading => reading.MeterId == meterId);
        var total = await readings.CountAsync(cancellationToken);
        var pageOfReadings = await readings.OrderByDescending(reading => reading.ReadingAtUtc).Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<EnergyReadingDto>(pageOfReadings.Select(reading => ToDto(reading, meter.Code)).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<EmissionFactorDto> SetEmissionFactorAsync(SetEmissionFactorRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Manage, cancellationToken);
        var factor = new EmissionFactor(request.EnergyType, request.UomCode, request.KilogramsCo2PerUnit, request.ValidFromUtc ?? clock.UtcNow, request.Source);
        db.EmissionFactors.Add(factor);
        audit.Record(AuditAction.BusinessEvent, nameof(EmissionFactor), factor.Id.ToString(), $"Emission factor {factor.EnergyType}/{factor.UomCode} set to {factor.KilogramsCo2PerUnit}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(factor);
    }

    public async Task<IReadOnlyList<EmissionFactorDto>> ListEmissionFactorsAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Read, cancellationToken);
        var factors = await db.EmissionFactors.AsNoTracking()
            .OrderBy(factor => factor.EnergyType).ThenBy(factor => factor.UomCode).ThenByDescending(factor => factor.ValidFromUtc)
            .ToListAsync(cancellationToken);
        return factors.Select(ToDto).ToList();
    }

    public async Task<EnergySummaryDto> SummaryAsync(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Energy.Read, cancellationToken);
        var periodEnd = toUtc ?? clock.UtcNow;
        var periodStart = fromUtc ?? periodEnd.AddDays(-30);
        if (periodStart >= periodEnd)
        {
            throw new ValidationFailedException("fromUtc", "The start of the period must be before its end.");
        }

        var readingsInPeriod = await (
            from reading in db.EnergyReadings.AsNoTracking()
            join meter in db.EnergyMeters.AsNoTracking() on reading.MeterId equals meter.Id
            where reading.ReadingAtUtc > periodStart && reading.ReadingAtUtc <= periodEnd && reading.Consumption > 0
            select new { meter.EnergyType, meter.UomCode, reading.ReadingAtUtc, reading.Consumption, reading.ProductionOrderNumber })
            .ToListAsync(cancellationToken);
        var factors = await db.EmissionFactors.AsNoTracking().ToListAsync(cancellationToken);

        // The latest factor that was valid when the energy was read applies.
        decimal? FactorFor(EnergyType energyType, string uomCode, DateTimeOffset at) => factors
            .Where(factor => factor.EnergyType == energyType && factor.UomCode == uomCode && factor.ValidFromUtc <= at)
            .OrderByDescending(factor => factor.ValidFromUtc)
            .Select(factor => (decimal?)factor.KilogramsCo2PerUnit)
            .FirstOrDefault();

        var rows = readingsInPeriod
            .Select(reading =>
            {
                var factor = FactorFor(reading.EnergyType, reading.UomCode, reading.ReadingAtUtc);
                return new { reading.EnergyType, reading.UomCode, reading.Consumption, reading.ProductionOrderNumber, FactorMissing = factor is null, Co2 = reading.Consumption * (factor ?? 0m) };
            })
            .ToList();

        var byType = rows
            .GroupBy(row => (row.EnergyType, row.UomCode))
            .Select(group => new EnergyTypeSummary(group.Key.EnergyType, group.Key.UomCode, group.Sum(row => row.Consumption), group.Sum(row => row.Co2), group.Any(row => row.FactorMissing)))
            .OrderBy(summary => summary.EnergyType).ThenBy(summary => summary.UomCode)
            .ToList();
        var orderNumbers = rows
            .Where(row => row.ProductionOrderNumber is not null)
            .Select(row => row.ProductionOrderNumber!)
            .Distinct()
            .ToList();
        var goodQuantityByOrder = await db.ProductionOrders.AsNoTracking()
            .Where(order => orderNumbers.Contains(order.Number))
            .ToDictionaryAsync(order => order.Number, order => order.GoodQuantity, cancellationToken);
        var byOrder = rows
            .Where(row => row.ProductionOrderNumber is not null)
            .GroupBy(row => (row.ProductionOrderNumber!, row.EnergyType, row.UomCode))
            .Select(group =>
            {
                var consumption = group.Sum(row => row.Consumption);
                var carbonDioxide = group.Sum(row => row.Co2);
                goodQuantityByOrder.TryGetValue(group.Key.Item1, out var goodQuantity);
                // Energy per good unit only means something once good units exist.
                decimal? consumptionPerUnit = goodQuantity > 0 ? Math.Round(consumption / goodQuantity, 6) : null;
                decimal? carbonDioxidePerUnit = goodQuantity > 0 ? Math.Round(carbonDioxide / goodQuantity, 6) : null;
                return new EnergyOrderSummary(group.Key.Item1, group.Key.EnergyType, group.Key.UomCode, consumption, carbonDioxide, goodQuantity, consumptionPerUnit, carbonDioxidePerUnit);
            })
            .OrderBy(summary => summary.ProductionOrderNumber).ThenBy(summary => summary.EnergyType)
            .ToList();
        return new EnergySummaryDto(periodStart, periodEnd, rows.Sum(row => row.Co2), byType, byOrder);
    }

    private async Task<EnergyMeter> LoadMeterAsync(Guid meterId, CancellationToken cancellationToken)
        => await db.EnergyMeters.FirstOrDefaultAsync(existing => existing.Id == meterId, cancellationToken)
            ?? throw new NotFoundException("EnergyMeter", meterId);

    private static EnergyMeterDto ToDto(EnergyMeter meter) => new(
        meter.Id, meter.Code, meter.Name, meter.EnergyType, meter.UomCode, meter.EquipmentCode, meter.ProductionLineCode,
        meter.IsActive, meter.LastReadingValue, meter.LastReadingAtUtc);

    private static EnergyReadingDto ToDto(EnergyReading reading, string meterCode) => new(
        reading.Id, meterCode, reading.ReadingAtUtc, reading.ReadingValue, reading.Consumption, reading.MeterWasReplaced,
        reading.ProductionOrderNumber, reading.RecordedBy);

    private static EmissionFactorDto ToDto(EmissionFactor factor)
        => new(factor.Id, factor.EnergyType, factor.UomCode, factor.KilogramsCo2PerUnit, factor.ValidFromUtc, factor.Source);
}
