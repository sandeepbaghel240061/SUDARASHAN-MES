namespace MES.Domain.Inventory;

/// <summary>A stock balance that may be picked from.</summary>
public sealed record PickCandidate(
    Guid BalanceId,
    Guid? LotId,
    decimal AvailableQuantity,
    DateOnly? ExpiresOn,
    DateTimeOffset FirstReceivedAtUtc);

/// <summary>A quantity to take from one balance.</summary>
public sealed record StockPick(Guid BalanceId, Guid? LotId, decimal Quantity);

/// <summary>The picks for a requested quantity, and what could not be covered.</summary>
public sealed record PickResult(IReadOnlyList<StockPick> Picks, decimal ShortQuantity)
{
    public bool IsComplete => ShortQuantity == 0;
}

/// <summary>Chooses which stock to use: earliest expiry first (FEFO), then oldest lot first (FIFO).</summary>
public static class StockPicking
{
    public static PickResult FirstExpiryFirstOut(IEnumerable<PickCandidate> candidates, decimal requestedQuantity)
    {
        if (requestedQuantity <= 0)
        {
            return new PickResult([], 0);
        }
        var orderedCandidates = candidates
            .Where(candidate => candidate.AvailableQuantity > 0)
            .OrderBy(candidate => candidate.ExpiresOn is null ? 1 : 0)
            .ThenBy(candidate => candidate.ExpiresOn ?? DateOnly.MaxValue)
            .ThenBy(candidate => candidate.FirstReceivedAtUtc)
            .ThenBy(candidate => candidate.AvailableQuantity)
            .ToList();
        var picks = new List<StockPick>();
        var remainingQuantity = requestedQuantity;
        foreach (var candidate in orderedCandidates)
        {
            if (remainingQuantity == 0)
            {
                break;
            }
            var quantityFromThisBalance = Math.Min(candidate.AvailableQuantity, remainingQuantity);
            picks.Add(new StockPick(candidate.BalanceId, candidate.LotId, quantityFromThisBalance));
            remainingQuantity = remainingQuantity - quantityFromThisBalance;
        }
        return new PickResult(picks, remainingQuantity);
    }
}
