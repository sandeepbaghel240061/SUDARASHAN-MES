using MES.Domain.Production;

namespace MES.Application.Abstractions;

/// <summary>A change of the consumed quantity of one order component (in the component's unit).</summary>
public sealed record ComponentConsumptionChange(Guid OrderComponentId, decimal QuantityChange);

/// <summary>
/// Posts the stock of components that production execution consumed automatically (backflush). The production
/// module calls it after a production report or a reversal and before saving, so stock, genealogy and the order are
/// saved together. Without the inventory module nothing is posted.
/// </summary>
public interface IOrderMaterialPosting
{
    Task PostBackflushAsync(
        ProductionOrder order,
        int operationNumber,
        IReadOnlyList<ComponentConsumptionChange> changes,
        CancellationToken cancellationToken = default);
}

/// <summary>Used when the inventory module is not installed: consumption stays recorded on the order only.</summary>
internal sealed class NoOrderMaterialPosting : IOrderMaterialPosting
{
    public Task PostBackflushAsync(
        ProductionOrder order,
        int operationNumber,
        IReadOnlyList<ComponentConsumptionChange> changes,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
