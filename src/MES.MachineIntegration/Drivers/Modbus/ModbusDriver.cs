using System.IO.Ports;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using ModbusAddress = MES.Domain.Machines.ModbusAddress;

namespace MES.MachineIntegration.Drivers.Modbus;

public enum ModbusTransportKind
{
    Tcp = 1,
    RtuSerial = 2,
    RtuOverTcp = 3,
}

/// <summary>
/// Modbus TCP and RTU driver. Options (JSON): unitId (default 1), wordOrder ("HighFirst" default or "LowFirst"),
/// and for a serial port baudRate (9600), parity (None, Even, Odd), dataBits (8), stopBits (One, Two).
/// Reads are grouped into blocks (<see cref="ModbusReadPlanner"/>); a device exception fails only the tags of the
/// block, a communication error fails the connection.
/// </summary>
public sealed class ModbusDriver : IProtocolDriver
{
    private readonly EdgeConnectionDefinition _connection;
    private readonly IModbusTransport _transport;
    private readonly byte _unitId;
    private readonly bool _lowWordFirst;
    private IReadOnlyList<ReadBlock>? _plan;
    private IReadOnlyList<EdgeTagDefinition>? _plannedFor;

    public ModbusDriver(EdgeConnectionDefinition connection, ModbusTransportKind kind)
        : this(connection, CreateTransport(connection, kind))
    {
    }

    public ModbusDriver(EdgeConnectionDefinition connection, IModbusTransport transport)
    {
        _connection = connection;
        _transport = transport;
        var options = new DriverOptions(connection.OptionsJson);
        _unitId = (byte)Math.Clamp(options.GetInt("unitId", 1), 0, 255);
        var wordOrder = options.GetString("wordOrder") ?? "HighFirst";
        _lowWordFirst = string.Equals(wordOrder, "LowFirst", StringComparison.OrdinalIgnoreCase);
    }

    public bool IsConnected => _transport.IsConnected;

    public Task ConnectAsync(CancellationToken cancellationToken)
    {
        return _transport.ConnectAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        if (!ReferenceEquals(tags, _plannedFor))
        {
            _plan = ModbusReadPlanner.Plan(tags);
            _plannedFor = tags;
        }
        var readings = new List<DriverReading>(tags.Count);
        foreach (var block in _plan!)
        {
            var function = ModbusReadPlanner.ReadFunction(block.Table);
            var request = ModbusPdu.ReadRequest(function, block.StartAddress, block.Quantity);
            byte[] response;
            try
            {
                response = await _transport.ExchangeAsync(_unitId, request, cancellationToken);
                var timestamp = DateTimeOffset.UtcNow;
                if (block.Table is ModbusTable.Coil or ModbusTable.DiscreteInput)
                {
                    var bits = ModbusPdu.ParseBits(response, function, block.Quantity);
                    foreach (var plannedTag in block.Tags)
                    {
                        var bitIndex = plannedTag.Address.Offset - block.StartAddress;
                        string value;
                        if (bits[bitIndex])
                        {
                            value = "true";
                        }
                        else
                        {
                            value = "false";
                        }
                        readings.Add(new DriverReading(plannedTag.Tag.TagId, value, TagQuality.Good, timestamp));
                    }
                }
                else
                {
                    var registers = ModbusPdu.ParseRegisters(response, function, block.Quantity);
                    foreach (var plannedTag in block.Tags)
                    {
                        var registerIndex = plannedTag.Address.Offset - block.StartAddress;
                        var tagRegisters = registers.AsSpan(registerIndex, plannedTag.Length);
                        var value = ModbusValueCodec.Decode(tagRegisters, plannedTag.Tag.DataType, _lowWordFirst);
                        readings.Add(new DriverReading(plannedTag.Tag.TagId, value, TagQuality.Good, timestamp));
                    }
                }
            }
            catch (ModbusDeviceException exception)
            {
                var timestamp = DateTimeOffset.UtcNow;
                foreach (var plannedTag in block.Tags)
                {
                    readings.Add(DriverReading.Bad(plannedTag.Tag.TagId, timestamp, exception.Message));
                }
            }
            catch (InvalidDataException exception)
            {
                throw new DriverConnectionException(exception.Message, exception);
            }
        }
        return readings;
    }

    public async Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken)
    {
        var address = ModbusAddress.Parse(tag.Address);
        byte[] request;
        byte function;
        switch (address.Table)
        {
            case ModbusTable.Coil:
                function = ModbusFunction.WriteSingleCoil;
                request = ModbusPdu.WriteSingleCoilRequest(address.Offset, SignalProcessing.IsTrue(rawValue));
                break;
            case ModbusTable.HoldingRegister:
                var registers = ModbusValueCodec.Encode(rawValue, tag.DataType, _lowWordFirst);
                if (registers.Length == 1)
                {
                    function = ModbusFunction.WriteSingleRegister;
                    request = ModbusPdu.WriteSingleRegisterRequest(address.Offset, registers[0]);
                }
                else
                {
                    function = ModbusFunction.WriteMultipleRegisters;
                    request = ModbusPdu.WriteMultipleRegistersRequest(address.Offset, registers);
                }
                break;
            default:
                throw new InvalidOperationException($"Tag {tag.Code} is in a read-only Modbus table.");
        }
        var response = await _transport.ExchangeAsync(_unitId, request, cancellationToken);
        ModbusPdu.EnsureSuccess(function, response);
    }

    public ValueTask DisposeAsync()
    {
        return _transport.DisposeAsync();
    }

    private static IModbusTransport CreateTransport(EdgeConnectionDefinition connection, ModbusTransportKind kind)
    {
        var timeout = TimeSpan.FromMilliseconds(connection.TimeoutMilliseconds);
        switch (kind)
        {
            case ModbusTransportKind.Tcp:
                return new ModbusTcpTransport(connection.Endpoint, connection.Port ?? 502, timeout);
            case ModbusTransportKind.RtuOverTcp:
                return ModbusRtuTransport.OverTcp(connection.Endpoint, connection.Port ?? 4001, timeout);
            default:
                var options = new DriverOptions(connection.OptionsJson);
                var parity = Enum.Parse<Parity>(options.GetString("parity") ?? "None", ignoreCase: true);
                var stopBits = Enum.Parse<StopBits>(options.GetString("stopBits") ?? "One", ignoreCase: true);
                return ModbusRtuTransport.OverSerialPort(
                    connection.Endpoint,
                    options.GetInt("baudRate", 9600),
                    parity,
                    options.GetInt("dataBits", 8),
                    stopBits,
                    timeout);
        }
    }
}
