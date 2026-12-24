using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.ModelDefects;
using MES.Domain.Rework;
using Microsoft.EntityFrameworkCore;

namespace MES.Rework;

/// <summary>
/// Blocks the booking of good units that have open defects. A defect is open while its rework order is not yet
/// completed (repaired, accepted by concession, returned), scrapped or cancelled, and while a 3D model defect is
/// not resolved or cancelled.
/// <list type="bullet">
/// <item>With a serial number: the unit must have no open defect at all.</item>
/// <item>Without: the defective quantity logged against the order must stay outside the good quantity, so that
/// good booked plus open defective quantity never exceeds the order quantity.</item>
/// </list>
/// </summary>
internal sealed class UnitBookingGate(IApplicationDbContext db) : IUnitBookingGate
{
    public async Task EnsureCanBookAsync(UnitBookingCheck check, CancellationToken cancellationToken = default)
    {
        var openReworkStatuses = new[] { ReworkStatus.Open, ReworkStatus.InProgress, ReworkStatus.AwaitingReinspection };

        if (!string.IsNullOrWhiteSpace(check.SerialNumber))
        {
            var serialNumber = check.SerialNumber.Trim().ToUpperInvariant();
            var reworkNumbers = await db.ReworkOrders.AsNoTracking()
                .Where(order => order.SerialNumber == serialNumber && openReworkStatuses.Contains(order.Status))
                .Select(order => order.Number + " (" + order.Status + ")")
                .ToListAsync(cancellationToken);
            var defectNumbers = await db.ModelDefects.AsNoTracking()
                .Where(defect => defect.SerialNumber == serialNumber && defect.Status == ModelDefectStatus.Open)
                .Select(defect => defect.Number)
                .ToListAsync(cancellationToken);
            var openDefects = reworkNumbers.Concat(defectNumbers).ToList();
            if (openDefects.Count > 0)
            {
                throw new ConflictException(
                    $"Unit {serialNumber} cannot be booked: it has {openDefects.Count} open defect(s): {string.Join(", ", openDefects)}. "
                    + "Repair or scrap the unit, or accept it by concession, before booking it.");
            }
            return;
        }

        var openOrderReworks = await db.ReworkOrders.AsNoTracking()
            .Where(order => order.ProductionOrderId == check.ProductionOrderId && order.SerialUnitId == null && openReworkStatuses.Contains(order.Status))
            .Select(order => new { order.Number, order.Quantity })
            .ToListAsync(cancellationToken);
        var openOrderDefects = await db.ModelDefects.AsNoTracking()
            .Where(defect => defect.ProductionOrderId == check.ProductionOrderId && defect.SerialUnitId == null && defect.Status == ModelDefectStatus.Open)
            .Select(defect => new { defect.Number, defect.Quantity })
            .ToListAsync(cancellationToken);
        var openQuantity = openOrderReworks.Sum(item => item.Quantity) + openOrderDefects.Sum(item => item.Quantity);
        if (openQuantity > 0 && check.GoodAlreadyBooked + check.GoodToBook + openQuantity > check.OrderQuantity)
        {
            var names = openOrderReworks.Select(item => item.Number).Concat(openOrderDefects.Select(item => item.Number));
            throw new ConflictException(
                $"Order {check.OrderNumber}: {openQuantity:0.###} unit(s) have open defects ({string.Join(", ", names)}) and cannot be booked good. "
                + $"At most {Math.Max(0, check.OrderQuantity - check.GoodAlreadyBooked - openQuantity):0.###} more can be booked until the defects are repaired, scrapped or accepted.");
        }
    }
}
