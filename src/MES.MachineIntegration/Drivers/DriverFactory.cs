using MES.Domain.Machines;
using MES.MachineIntegration.Drivers.Modbus;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Logging;

namespace MES.MachineIntegration.Drivers;

public interface IDriverFactory
{
    IProtocolDriver Create(EdgeConnectionDefinition connection, bool allowSimulation);
}

/// <summary>Creates the driver for a connection's protocol.</summary>
public sealed class DriverFactory(ILoggerFactory loggerFactory, IHttpClientFactory? httpClientFactory = null) : IDriverFactory
{
    public IProtocolDriver Create(EdgeConnectionDefinition connection, bool allowSimulation)
    {
        switch (connection.Protocol)
        {
            case MachineProtocol.ModbusTcp:
                return new ModbusDriver(connection, ModbusTransportKind.Tcp);
            case MachineProtocol.ModbusRtu:
                if (connection.Port is not null)
                {
                    return new ModbusDriver(connection, ModbusTransportKind.RtuOverTcp);
                }
                return new ModbusDriver(connection, ModbusTransportKind.RtuSerial);
            case MachineProtocol.Mqtt:
                return new MqttDriver(connection, loggerFactory.CreateLogger<MqttDriver>());
            case MachineProtocol.OpcUa:
                return new OpcUaDriver(connection, loggerFactory.CreateLogger<OpcUaDriver>());
            case MachineProtocol.Rest:
                HttpClient httpClient;
                if (httpClientFactory is not null)
                {
                    httpClient = httpClientFactory.CreateClient("machine-rest");
                }
                else
                {
                    httpClient = new HttpClient();
                }
                return new RestDriver(connection, httpClient);
            case MachineProtocol.Simulator:
                if (!allowSimulation)
                {
                    throw new InvalidOperationException(
                        $"Connection {connection.Code} uses the simulator, which is only allowed in development and test environments.");
                }
                return new SimulatorDriver(connection);
            default:
                throw new NotSupportedException(
                    $"Protocol {connection.Protocol} of connection {connection.Code} is not implemented in this gateway.");
        }
    }
}
