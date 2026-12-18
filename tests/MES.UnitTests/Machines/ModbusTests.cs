using System.Net;
using System.Net.Sockets;
using MES.Domain.Machines;
using MES.MachineIntegration.Drivers.Modbus;
using MES.MachineIntegration.Edge;

namespace MES.UnitTests.Machines;

public sealed class ModbusTests
{
    [Fact]
    public void Crc16_matches_the_modbus_reference_value()
    {
        // Read holding registers, unit 1, address 0, quantity 10: the reference frame ends with C5 CD.
        byte[] frame = [0x01, 0x03, 0x00, 0x00, 0x00, 0x0A];

        var crc = ModbusPdu.Crc16(frame);

        ((byte)(crc & 0xFF)).ShouldBe((byte)0xC5);
        ((byte)(crc >> 8)).ShouldBe((byte)0xCD);
    }

    [Theory]
    [InlineData("-2", TagDataType.Int16, false)]
    [InlineData("65000", TagDataType.UInt16, false)]
    [InlineData("-123456789", TagDataType.Int32, false)]
    [InlineData("-123456789", TagDataType.Int32, true)]
    [InlineData("4000000000", TagDataType.UInt32, false)]
    [InlineData("12.5", TagDataType.Float32, false)]
    [InlineData("-9876543210", TagDataType.Int64, true)]
    [InlineData("3.141592653589793", TagDataType.Float64, false)]
    public void Values_survive_encoding_and_decoding(string value, TagDataType dataType, bool lowWordFirst)
    {
        var registers = ModbusValueCodec.Encode(value, dataType, lowWordFirst);

        var decoded = ModbusValueCodec.Decode(registers, dataType, lowWordFirst);

        decoded.ShouldBe(value);
    }

    [Fact]
    public void Word_order_changes_the_register_layout()
    {
        var highFirst = ModbusValueCodec.Encode("65536", TagDataType.Int32, false);
        var lowFirst = ModbusValueCodec.Encode("65536", TagDataType.Int32, true);

        highFirst.ShouldBe(new ushort[] { 1, 0 });
        lowFirst.ShouldBe(new ushort[] { 0, 1 });
    }

    [Fact]
    public void Read_planner_groups_nearby_registers_and_splits_tables()
    {
        var tags = new List<EdgeTagDefinition>
        {
            Tag("holding:0", TagDataType.Int16),
            Tag("holding:1", TagDataType.Float32),
            Tag("holding:10", TagDataType.Int16),
            Tag("holding:200", TagDataType.Int16),
            Tag("coil:3", TagDataType.Boolean),
        };

        var blocks = ModbusReadPlanner.Plan(tags);

        blocks.Count.ShouldBe(3);
        var firstHoldingBlock = blocks.Single(block => block.Table == ModbusTable.HoldingRegister && block.StartAddress == 0);
        firstHoldingBlock.Quantity.ShouldBe((ushort)11);
        firstHoldingBlock.Tags.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Tcp_driver_reads_and_writes_a_device()
    {
        await using var device = new FakeModbusDevice();
        device.HoldingRegisters[0] = 42;
        device.HoldingRegisters[1] = 0x4148; // 12.5 as Float32, high word first
        device.HoldingRegisters[2] = 0x0000;
        device.Coils[5] = true;

        var speedTag = Tag("holding:0", TagDataType.Int16, TagAccess.ReadWrite);
        var temperatureTag = Tag("holding:1", TagDataType.Float32);
        var runningTag = Tag("coil:5", TagDataType.Boolean, TagAccess.ReadWrite);
        var tags = new List<EdgeTagDefinition> { speedTag, temperatureTag, runningTag };
        var connection = Connection(device.Port, tags);

        await using var driver = new ModbusDriver(connection, ModbusTransportKind.Tcp);
        await driver.ConnectAsync(TestContext.Current.CancellationToken);
        var readings = await driver.ReadAsync(tags, TestContext.Current.CancellationToken);

        readings.Single(reading => reading.TagId == speedTag.TagId).Value.ShouldBe("42");
        readings.Single(reading => reading.TagId == temperatureTag.TagId).Value.ShouldBe("12.5");
        readings.Single(reading => reading.TagId == runningTag.TagId).Value.ShouldBe("true");

        await driver.WriteAsync(speedTag, "1500", TestContext.Current.CancellationToken);
        await driver.WriteAsync(runningTag, "false", TestContext.Current.CancellationToken);

        device.HoldingRegisters[0].ShouldBe((ushort)1500);
        device.Coils[5].ShouldBeFalse();
    }

    [Fact]
    public async Task Device_exception_marks_only_the_tags_of_that_block_bad()
    {
        await using var device = new FakeModbusDevice(registerCount: 50);
        var validTag = Tag("holding:0", TagDataType.Int16);
        var outOfRangeTag = Tag("input:5000", TagDataType.Int16);
        var tags = new List<EdgeTagDefinition> { validTag, outOfRangeTag };
        var connection = Connection(device.Port, tags);

        await using var driver = new ModbusDriver(connection, ModbusTransportKind.Tcp);
        await driver.ConnectAsync(TestContext.Current.CancellationToken);
        var readings = await driver.ReadAsync(tags, TestContext.Current.CancellationToken);

        readings.Single(reading => reading.TagId == validTag.TagId).Quality.ShouldBe(TagQuality.Good);
        readings.Single(reading => reading.TagId == outOfRangeTag.TagId).Quality.ShouldBe(TagQuality.Bad);
    }

    internal static EdgeTagDefinition Tag(string address, TagDataType dataType, TagAccess access = TagAccess.Read)
    {
        return new EdgeTagDefinition(Guid.NewGuid(), address.Replace(':', '-'), address, dataType, access, 1m, 0m, 0m, false);
    }

    private static EdgeConnectionDefinition Connection(int port, IReadOnlyList<EdgeTagDefinition> tags)
    {
        return new EdgeConnectionDefinition(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "PLC1",
            "M1",
            MachineProtocol.ModbusTcp,
            "127.0.0.1",
            port,
            null,
            1000,
            3000,
            1,
            5,
            tags);
    }
}

/// <summary>A minimal Modbus TCP device for tests (function codes 1, 2, 3, 4, 5, 6 and 16).</summary>
internal sealed class FakeModbusDevice : IAsyncDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stopSource = new();
    private readonly Task _acceptTask;

    public FakeModbusDevice(int registerCount = 1000)
    {
        HoldingRegisters = new ushort[registerCount];
        InputRegisters = new ushort[registerCount];
        Coils = new bool[registerCount];
        DiscreteInputs = new bool[registerCount];
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _acceptTask = AcceptAsync(_stopSource.Token);
    }

    public int Port { get; }
    public ushort[] HoldingRegisters { get; }
    public ushort[] InputRegisters { get; }
    public bool[] Coils { get; }
    public bool[] DiscreteInputs { get; }

    public async ValueTask DisposeAsync()
    {
        await _stopSource.CancelAsync();
        _listener.Stop();
        try
        {
            await _acceptTask;
        }
        catch (Exception)
        {
            // Stopped.
        }
    }

    private async Task AcceptAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(cancellationToken);
            _ = ServeAsync(client, cancellationToken);
        }
    }

    private async Task ServeAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            var stream = client.GetStream();
            var header = new byte[7];
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await stream.ReadExactlyAsync(header, cancellationToken);
                }
                catch (Exception)
                {
                    return;
                }
                var length = (header[4] << 8) | header[5];
                var pdu = new byte[length - 1];
                await stream.ReadExactlyAsync(pdu, cancellationToken);

                var responsePdu = Handle(pdu);
                var response = new byte[7 + responsePdu.Length];
                response[0] = header[0];
                response[1] = header[1];
                response[4] = (byte)((responsePdu.Length + 1) >> 8);
                response[5] = (byte)((responsePdu.Length + 1) & 0xFF);
                response[6] = header[6];
                responsePdu.CopyTo(response, 7);
                await stream.WriteAsync(response, cancellationToken);
            }
        }
    }

    private byte[] Handle(byte[] pdu)
    {
        var functionCode = pdu[0];
        var address = (pdu[1] << 8) | pdu[2];
        var quantityOrValue = (pdu[3] << 8) | pdu[4];
        switch (functionCode)
        {
            case 1:
            case 2:
            {
                var bits = functionCode == 1 ? Coils : DiscreteInputs;
                if (address + quantityOrValue > bits.Length)
                {
                    return [(byte)(functionCode | 0x80), 2];
                }
                var byteCount = (quantityOrValue + 7) / 8;
                var response = new byte[2 + byteCount];
                response[0] = functionCode;
                response[1] = (byte)byteCount;
                for (var index = 0; index < quantityOrValue; index++)
                {
                    if (bits[address + index])
                    {
                        response[2 + index / 8] |= (byte)(1 << (index % 8));
                    }
                }
                return response;
            }
            case 3:
            case 4:
            {
                var registers = functionCode == 3 ? HoldingRegisters : InputRegisters;
                if (address + quantityOrValue > registers.Length)
                {
                    return [(byte)(functionCode | 0x80), 2];
                }
                var response = new byte[2 + quantityOrValue * 2];
                response[0] = functionCode;
                response[1] = (byte)(quantityOrValue * 2);
                for (var index = 0; index < quantityOrValue; index++)
                {
                    response[2 + index * 2] = (byte)(registers[address + index] >> 8);
                    response[3 + index * 2] = (byte)(registers[address + index] & 0xFF);
                }
                return response;
            }
            case 5:
                Coils[address] = quantityOrValue == 0xFF00;
                return pdu[..5];
            case 6:
                HoldingRegisters[address] = (ushort)quantityOrValue;
                return pdu[..5];
            case 16:
            {
                for (var index = 0; index < quantityOrValue; index++)
                {
                    HoldingRegisters[address + index] = (ushort)((pdu[6 + index * 2] << 8) | pdu[7 + index * 2]);
                }
                return pdu[..5];
            }
            default:
                return [(byte)(functionCode | 0x80), 1];
        }
    }
}
