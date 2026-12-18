using System.Buffers.Binary;
using System.IO.Ports;
using System.Net.Sockets;

namespace MES.MachineIntegration.Drivers.Modbus;

/// <summary>Sends one request PDU to a unit and returns its response PDU.</summary>
public interface IModbusTransport : IAsyncDisposable
{
    bool IsConnected { get; }
    Task ConnectAsync(CancellationToken cancellationToken);
    Task<byte[]> ExchangeAsync(byte unitId, byte[] requestPdu, CancellationToken cancellationToken);
}

/// <summary>Reads exactly the requested number of bytes or throws when the peer closes the connection.</summary>
internal static class StreamReading
{
    public static async Task ReadExactlyAsync(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            var bytesRead = await stream.ReadAsync(buffer[totalRead..], cancellationToken);
            if (bytesRead == 0)
            {
                throw new DriverConnectionException("The device closed the connection.");
            }
            totalRead = totalRead + bytesRead;
        }
    }
}

/// <summary>Modbus TCP: MBAP header (transaction id, protocol 0, length, unit id) followed by the PDU.</summary>
public sealed class ModbusTcpTransport(string host, int port, TimeSpan timeout) : IModbusTransport
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private ushort _transactionId;

    public bool IsConnected => _client?.Connected == true;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await DisposeAsync();
        var client = new TcpClient { NoDelay = true };
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await client.ConnectAsync(host, port, timeoutSource.Token);
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            client.Dispose();
            throw new DriverConnectionException($"Cannot connect to {host}:{port}: {exception.Message}", exception);
        }
        _client = client;
        _stream = client.GetStream();
    }

    public async Task<byte[]> ExchangeAsync(byte unitId, byte[] requestPdu, CancellationToken cancellationToken)
    {
        var stream = _stream ?? throw new DriverConnectionException("Not connected.");
        _transactionId = unchecked((ushort)(_transactionId + 1));
        var transactionId = _transactionId;

        var frame = new byte[7 + requestPdu.Length];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(0), transactionId);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2), 0);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(4), (ushort)(requestPdu.Length + 1));
        frame[6] = unitId;
        requestPdu.CopyTo(frame, 7);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await stream.WriteAsync(frame, timeoutSource.Token);
            while (true)
            {
                var header = new byte[7];
                await StreamReading.ReadExactlyAsync(stream, header, timeoutSource.Token);
                var responseTransactionId = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(0));
                var length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(4));
                if (length < 2 || length > 260)
                {
                    throw new DriverConnectionException($"Invalid Modbus TCP length {length}.");
                }
                var responsePdu = new byte[length - 1];
                await StreamReading.ReadExactlyAsync(stream, responsePdu, timeoutSource.Token);
                // A late answer to an earlier (timed-out) request is skipped.
                if (responseTransactionId == transactionId)
                {
                    return responsePdu;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DriverConnectionException($"No answer from {host}:{port} within {timeout.TotalMilliseconds:0} ms.");
        }
        catch (IOException exception)
        {
            throw new DriverConnectionException($"Connection to {host}:{port} failed: {exception.Message}", exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        _stream?.Dispose();
        _client?.Dispose();
        _stream = null;
        _client = null;
        return ValueTask.CompletedTask;
    }
}

/// <summary>
/// Modbus RTU framing (unit id, PDU, CRC-16 low byte first) over a stream: a serial port, or a TCP connection to a
/// serial device server ("RTU over TCP").
/// </summary>
public sealed class ModbusRtuTransport : IModbusTransport
{
    private readonly Func<CancellationToken, Task<(Stream Stream, IDisposable Owner)>> _open;
    private readonly TimeSpan _timeout;
    private readonly string _description;
    private Stream? _stream;
    private IDisposable? _owner;

    public ModbusRtuTransport(
        Func<CancellationToken, Task<(Stream Stream, IDisposable Owner)>> open,
        TimeSpan timeout,
        string description)
    {
        _open = open;
        _timeout = timeout;
        _description = description;
    }

    public bool IsConnected => _stream is not null;

    public static ModbusRtuTransport OverTcp(string host, int port, TimeSpan timeout)
    {
        return new ModbusRtuTransport(
            async cancellationToken =>
            {
                var client = new TcpClient { NoDelay = true };
                using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutSource.CancelAfter(timeout);
                try
                {
                    await client.ConnectAsync(host, port, timeoutSource.Token);
                }
                catch (Exception exception) when (exception is SocketException or OperationCanceledException
                    && !cancellationToken.IsCancellationRequested)
                {
                    client.Dispose();
                    throw new DriverConnectionException($"Cannot connect to {host}:{port}: {exception.Message}", exception);
                }
                return (client.GetStream(), client);
            },
            timeout,
            $"{host}:{port}");
    }

    public static ModbusRtuTransport OverSerialPort(
        string portName,
        int baudRate,
        Parity parity,
        int dataBits,
        StopBits stopBits,
        TimeSpan timeout)
    {
        return new ModbusRtuTransport(
            _ =>
            {
                var serialPort = new SerialPort(portName, baudRate, parity, dataBits, stopBits)
                {
                    ReadTimeout = (int)timeout.TotalMilliseconds,
                    WriteTimeout = (int)timeout.TotalMilliseconds,
                };
                try
                {
                    serialPort.Open();
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                    or InvalidOperationException or ArgumentException)
                {
                    serialPort.Dispose();
                    throw new DriverConnectionException($"Cannot open serial port {portName}: {exception.Message}", exception);
                }
                return Task.FromResult<(Stream, IDisposable)>((serialPort.BaseStream, serialPort));
            },
            timeout,
            portName);
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await DisposeAsync();
        var (stream, owner) = await _open(cancellationToken);
        _stream = stream;
        _owner = owner;
    }

    public async Task<byte[]> ExchangeAsync(byte unitId, byte[] requestPdu, CancellationToken cancellationToken)
    {
        var stream = _stream ?? throw new DriverConnectionException("Not connected.");
        var frame = new byte[requestPdu.Length + 3];
        frame[0] = unitId;
        requestPdu.CopyTo(frame, 1);
        var crc = ModbusPdu.Crc16(frame.AsSpan(0, frame.Length - 2));
        frame[^2] = (byte)(crc & 0xFF);
        frame[^1] = (byte)(crc >> 8);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(_timeout);
        try
        {
            await stream.WriteAsync(frame, timeoutSource.Token);
            await stream.FlushAsync(timeoutSource.Token);

            var start = new byte[2];
            await StreamReading.ReadExactlyAsync(stream, start, timeoutSource.Token);
            var responseUnitId = start[0];
            var functionCode = start[1];

            byte[] rest;
            var isException = (functionCode & 0x80) != 0;
            var fixedLength = ModbusPdu.FixedResponseDataLength(functionCode);
            if (isException)
            {
                rest = new byte[1 + 2];
                await StreamReading.ReadExactlyAsync(stream, rest, timeoutSource.Token);
            }
            else if (fixedLength >= 0)
            {
                rest = new byte[fixedLength + 2];
                await StreamReading.ReadExactlyAsync(stream, rest, timeoutSource.Token);
            }
            else
            {
                var byteCountBuffer = new byte[1];
                await StreamReading.ReadExactlyAsync(stream, byteCountBuffer, timeoutSource.Token);
                var data = new byte[byteCountBuffer[0] + 2];
                await StreamReading.ReadExactlyAsync(stream, data, timeoutSource.Token);
                rest = new byte[1 + data.Length];
                rest[0] = byteCountBuffer[0];
                data.CopyTo(rest, 1);
            }

            var response = new byte[2 + rest.Length];
            response[0] = responseUnitId;
            response[1] = functionCode;
            rest.CopyTo(response, 2);
            var expectedCrc = ModbusPdu.Crc16(response.AsSpan(0, response.Length - 2));
            var receivedCrc = (ushort)(response[^2] | (response[^1] << 8));
            if (expectedCrc != receivedCrc)
            {
                throw new DriverConnectionException($"Modbus RTU checksum error from {_description}.");
            }
            if (responseUnitId != unitId)
            {
                throw new DriverConnectionException($"Answer from unit {responseUnitId}, expected unit {unitId}.");
            }
            return response[1..^2];
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DriverConnectionException($"No answer from {_description} within {_timeout.TotalMilliseconds:0} ms.");
        }
        catch (Exception exception) when (exception is IOException or TimeoutException)
        {
            throw new DriverConnectionException($"Communication with {_description} failed: {exception.Message}", exception);
        }
    }

    public ValueTask DisposeAsync()
    {
        _stream = null;
        _owner?.Dispose();
        _owner = null;
        return ValueTask.CompletedTask;
    }
}
