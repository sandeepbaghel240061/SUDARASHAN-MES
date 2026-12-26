namespace MES.Application.Abstractions;

/// <summary>Material weighed into a recipe batch that must leave the stock of its lot.</summary>
public sealed record DispensedLotUse(string MaterialCode, string LotNumber, decimal Quantity, string BatchNumber);

/// <summary>
/// Takes weighed material out of the stock of its lot. It only changes tracked entities; the calling service saves,
/// so the stock and the weighing record are stored together. Without the inventory module nothing is posted.
/// </summary>
public interface IDispensedLotStock
{
    /// <summary>True when stock is really posted (the inventory module is installed).</summary>
    bool PostsStock { get; }

    Task ConsumeAsync(DispensedLotUse use, CancellationToken cancellationToken = default);
}

/// <summary>Used when the inventory module is not installed.</summary>
internal sealed class NoDispensedLotStock : IDispensedLotStock
{
    public bool PostsStock => false;

    public Task ConsumeAsync(DispensedLotUse use, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
