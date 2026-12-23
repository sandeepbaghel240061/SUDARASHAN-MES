using MES.Domain.Machines;

namespace MES.MachineIntegration.Integrator;

/// <summary>
/// The value of one point as seen by a formula or a text template: the current value, its quality and time, and the
/// value it had before the change that triggered the evaluation (when there was one).
/// </summary>
public sealed record PointReading(
    string Alias,
    TagDataType DataType,
    string? Value,
    TagQuality Quality,
    DateTimeOffset? TimestampUtc,
    string? PreviousValue);

/// <summary>Finds point readings by the alias used inside <c>{...}</c> references.</summary>
public interface IPointReadings
{
    /// <summary>
    /// Looks up a point by its alias: <c>Connection\Group\Point</c>, or <c>Connection\Point</c> for a point that
    /// is not in a point group. Aliases are not case sensitive.
    /// </summary>
    bool TryGet(string alias, out PointReading reading);
}

/// <summary>Readings kept in a dictionary (used for the snapshot of an execution and in tests).</summary>
public sealed class PointReadingSet : IPointReadings
{
    private readonly Dictionary<string, PointReading> _readingByAlias = new(StringComparer.OrdinalIgnoreCase);

    public PointReadingSet() { }

    public PointReadingSet(IEnumerable<PointReading> readings)
    {
        foreach (var reading in readings)
        {
            Add(reading);
        }
    }

    public IReadOnlyCollection<PointReading> All => _readingByAlias.Values;

    public void Add(PointReading reading)
    {
        _readingByAlias[reading.Alias] = reading;
    }

    public bool TryGet(string alias, out PointReading reading)
    {
        return _readingByAlias.TryGetValue(alias.Trim(), out reading!);
    }
}
