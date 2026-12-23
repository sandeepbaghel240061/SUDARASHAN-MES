using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

/// <summary>Builds the alias of a point: <c>Connection\Group\Point</c>, or <c>Connection\Point</c> without a group.</summary>
public static class PointAlias
{
    public static string For(string connectionCode, string? pointGroup, string tagCode)
    {
        if (string.IsNullOrEmpty(pointGroup))
        {
            return connectionCode + "\\" + tagCode;
        }
        return connectionCode + "\\" + pointGroup + "\\" + tagCode;
    }
}

/// <summary>A point of a gateway with its alias, tag and connection.</summary>
internal sealed record IndexedPoint(string Alias, MachineTag Tag, MachineConnection Connection);

/// <summary>All points of the connections of one gateway, found by tag id or by alias (not case sensitive).</summary>
internal sealed class PointIndex
{
    private readonly Dictionary<Guid, IndexedPoint> _pointByTagId = [];
    private readonly Dictionary<string, IndexedPoint> _pointByAlias = new(StringComparer.OrdinalIgnoreCase);

    public PointIndex(IEnumerable<MachineConnection> connections)
    {
        foreach (var connection in connections)
        {
            foreach (var tag in connection.Tags)
            {
                var alias = PointAlias.For(connection.Code, tag.PointGroup, tag.Code);
                var point = new IndexedPoint(alias, tag, connection);
                _pointByTagId[tag.Id] = point;
                _pointByAlias[alias] = point;
            }
        }
    }

    public IReadOnlyCollection<IndexedPoint> All => _pointByTagId.Values;

    public IndexedPoint? ByTagId(Guid tagId)
    {
        return _pointByTagId.GetValueOrDefault(tagId);
    }

    public IndexedPoint? ByAlias(string alias)
    {
        return _pointByAlias.GetValueOrDefault(alias.Trim());
    }
}
