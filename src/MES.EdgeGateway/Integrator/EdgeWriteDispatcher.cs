using MES.MachineIntegration.Edge;

namespace MES.EdgeGateway.Integrator;

/// <summary>Knows the running connections of the gateway, so the action engine can write values to the machines.</summary>
public sealed class EdgeWriteDispatcher : IEdgeWriteDispatcher
{
    private readonly Lock _lock = new();
    private Dictionary<Guid, ConnectionRunner> _runnerByConnectionId = [];

    public void SetRunners(IEnumerable<ConnectionRunner> runners)
    {
        lock (_lock)
        {
            _runnerByConnectionId = runners.ToDictionary(runner => runner.ConnectionId);
        }
    }

    public bool TryQueueWrite(EdgeWriteCommand command)
    {
        ConnectionRunner? runner;
        lock (_lock)
        {
            _runnerByConnectionId.TryGetValue(command.ConnectionId, out runner);
        }
        if (runner is null)
        {
            return false;
        }
        runner.QueueWrite(command);
        return true;
    }
}
