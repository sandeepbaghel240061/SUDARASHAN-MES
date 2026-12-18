using MES.Domain.Common;

namespace MES.Domain.MasterData;

/// <summary>
/// Converts quantities between units using a graph of defined conversions. Conversions are
/// usable in both directions and can be chained (e.g. G -> KG -> T). Only units in the same
/// category can be connected; that is enforced when conversions are created.
/// </summary>
public sealed class UomConverter
{
    private readonly Dictionary<Guid, List<(Guid To, decimal Factor)>> _edges = [];

    public UomConverter(IEnumerable<UomConversion> conversions)
    {
        foreach (var uomConversion in conversions)
        {
            Add(uomConversion.FromUomId, uomConversion.ToUomId, uomConversion.Factor);
            Add(uomConversion.ToUomId, uomConversion.FromUomId, 1m / uomConversion.Factor);
        }
    }

    private void Add(Guid from, Guid to, decimal factor)
    {
        if (!_edges.TryGetValue(from, out var list))
        {
            _edges[from] = list = [];
        }
        list.Add((to, factor));
    }

    /// <summary>Returns the multiplication factor from one unit to another, or null when not connected.</summary>
    public decimal? FindFactor(Guid from, Guid to)
    {
        if (from == to)
        {
            return 1m;
        }
        var visited = new HashSet<Guid> { from };
        var queue = new Queue<(Guid Node, decimal Factor)>();
        queue.Enqueue((from, 1m));
        while (queue.Count > 0)
        {
            var (node, factor) = queue.Dequeue();
            if (!_edges.TryGetValue(node, out var next))
            {
                continue;
            }
            foreach (var (target, otherFactor) in next)
            {
                if (!visited.Add(target))
                {
                    continue;
                }
                var total = factor * otherFactor;
                if (target == to)
                {
                    return total;
                }
                queue.Enqueue((target, total));
            }
        }
        return null;
    }

    public decimal Convert(decimal quantity, Guid from, Guid to, int? roundToDecimals = null)
    {
        var factor = FindFactor(from, to) ?? throw new DomainException("No conversion is defined between these units.");
        var result = quantity * factor;
        return roundToDecimals is null
            ? result
            : Math.Round(result, roundToDecimals.Value, MidpointRounding.AwayFromZero);
    }
}
