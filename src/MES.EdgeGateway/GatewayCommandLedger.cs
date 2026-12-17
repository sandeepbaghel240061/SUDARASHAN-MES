using System.Collections.Concurrent;
using MES.MachineIntegration.Edge;

namespace MES.EdgeGateway;

/// <summary>
/// Remembers which write commands were already executed (so a command delivered twice is written only once) and
/// collects their results until the next upload reports them to the MES.
/// </summary>
public sealed class GatewayCommandLedger
{
    private static readonly TimeSpan RememberFor = TimeSpan.FromHours(2);

    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _handledCommands = new();
    private readonly ConcurrentQueue<EdgeCommandResult> _unreportedResults = new();

    /// <summary>True the first time a command id is seen; false for a repeat.</summary>
    public bool TryBegin(Guid commandId, DateTimeOffset nowUtc)
    {
        ForgetOldCommands(nowUtc);
        return _handledCommands.TryAdd(commandId, nowUtc);
    }

    public void RecordResult(EdgeCommandResult result)
    {
        _unreportedResults.Enqueue(result);
    }

    /// <summary>Takes the results to report in the next upload.</summary>
    public IReadOnlyList<EdgeCommandResult> TakeUnreportedResults()
    {
        var results = new List<EdgeCommandResult>();
        while (_unreportedResults.TryDequeue(out var result))
        {
            results.Add(result);
        }
        return results;
    }

    /// <summary>Puts results back when an upload failed, so they are reported in the next attempt.</summary>
    public void ReturnUnreportedResults(IReadOnlyList<EdgeCommandResult> results)
    {
        foreach (var result in results)
        {
            _unreportedResults.Enqueue(result);
        }
    }

    private void ForgetOldCommands(DateTimeOffset nowUtc)
    {
        foreach (var entry in _handledCommands)
        {
            if (nowUtc - entry.Value > RememberFor)
            {
                _handledCommands.TryRemove(entry.Key, out _);
            }
        }
    }
}
