using Opc.Ua;
using Opc.Ua.Server;

namespace MES.OpcSimulator;

/// <summary>The OPC UA server: the standard server with the simulation's node manager added.</summary>
public sealed class SimulatorServer(MachineSimulation simulation) : StandardServer
{
    protected override MasterNodeManager CreateMasterNodeManager(
        IServerInternal server,
        ApplicationConfiguration configuration)
    {
        var nodeManagers = new INodeManager[] { new SimulationNodeManager(server, configuration, simulation) };
        return new MasterNodeManager(server, configuration, null, nodeManagers);
    }
}
