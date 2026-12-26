using System.Globalization;
using System.IO.Ports;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using MES.Application.Common;
using MES.Domain.Dispensing;

namespace MES.Dispensing;

/// <summary>One weight read from a scale.</summary>
public sealed record ScaleReadingDto(decimal Weight, string UnitCode, bool IsStable, string RawLine);

/// <summary>Reads the current weight of a scale through its network or serial connection.</summary>
public interface IScaleReader
{
    Task<ScaleReadingDto> ReadAsync(WeighingScale scale, CancellationToken cancellationToken = default);
}

/// <summary>
/// Turns one line of text from a scale into a weight. Understands the Mettler Toledo SICS answer
/// ("S S      100.00 g", "S D      98.20 g") and the lines that scales send continuously
/// ("ST,GS,   100.00 g", "US,GS,   100.00 g", "+  100.00 kg").
/// </summary>
public static class ScaleLineParser
{
    private static readonly Regex NumberWithUnit = new(
        @"(?<number>[+-]?\s*\d+(?:[.,]\d+)?)\s*(?<unit>kg|g|mg|lb|oz)?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static ScaleReadingDto? Parse(string? line, string fallbackUnitCode)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }
        var trimmed = line.Trim();
        var isSicsError = trimmed.Equals("S I", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("S +", StringComparison.Ordinal)
            || trimmed.Equals("S -", StringComparison.Ordinal);
        if (isSicsError)
        {
            // Error answers of SICS: command not executable, overload, underload.
            return null;
        }
        var match = NumberWithUnit.Match(trimmed);
        if (!match.Success)
        {
            return null;
        }
        var numberText = match.Groups["number"].Value.Replace(" ", string.Empty).Replace(',', '.');
        if (!decimal.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out var weight))
        {
            return null;
        }
        var unit = match.Groups["unit"].Success ? match.Groups["unit"].Value.ToLowerInvariant() : fallbackUnitCode;
        return new ScaleReadingDto(weight, unit, IsStable(trimmed), trimmed);
    }

    private static bool IsStable(string line)
    {
        // SICS: "S S ..." stable, "S D ..." dynamic. Continuous: "ST," stable, "US," unstable, "?" or "M" moving.
        if (line.StartsWith("S S", StringComparison.OrdinalIgnoreCase) || line.StartsWith("ST", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (line.StartsWith("S D", StringComparison.OrdinalIgnoreCase)
            || line.StartsWith("US", StringComparison.OrdinalIgnoreCase)
            || line.Contains('?'))
        {
            return false;
        }
        // No status in the line: the scale only sends stable weights.
        return true;
    }
}

internal sealed class ScaleReader : IScaleReader
{
    private const int TimeoutMilliseconds = 3000;
    private const int MaximumLinesToRead = 30;

    public async Task<ScaleReadingDto> ReadAsync(WeighingScale scale, CancellationToken cancellationToken = default)
    {
        if (scale.ConnectionType == ScaleConnectionType.Manual)
        {
            throw new ConflictException($"Scale {scale.Code} has no connection: type the weight by hand or set up a network or serial connection.");
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeoutMilliseconds);
        try
        {
            return scale.ConnectionType == ScaleConnectionType.Tcp
                ? await ReadFromNetworkAsync(scale, timeout.Token)
                : await ReadFromSerialPortAsync(scale, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ConflictException($"Scale {scale.Code} did not answer within {TimeoutMilliseconds / 1000} seconds.");
        }
        catch (Exception exception) when (exception is SocketException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            throw new ConflictException($"Scale {scale.Code} could not be read: {exception.Message}");
        }
    }

    private async Task<ScaleReadingDto> ReadFromNetworkAsync(WeighingScale scale, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(scale.ConnectionAddress!, scale.ConnectionPort!.Value, cancellationToken);
        return await ReadLinesAsync(client.GetStream(), scale, cancellationToken);
    }

    private async Task<ScaleReadingDto> ReadFromSerialPortAsync(WeighingScale scale, CancellationToken cancellationToken)
    {
        using var port = new SerialPort(scale.ConnectionAddress!, scale.BaudRate!.Value, Parity.None, 8, StopBits.One)
        {
            ReadTimeout = TimeoutMilliseconds,
            WriteTimeout = TimeoutMilliseconds,
        };
        port.Open();
        return await ReadLinesAsync(port.BaseStream, scale, cancellationToken);
    }

    private static async Task<ScaleReadingDto> ReadLinesAsync(Stream stream, WeighingScale scale, CancellationToken cancellationToken)
    {
        if (scale.Protocol == ScaleProtocol.Sics)
        {
            var request = Encoding.ASCII.GetBytes("SI\r\n");
            await stream.WriteAsync(request, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 256, leaveOpen: true);
        ScaleReadingDto? lastUnstable = null;
        for (var lineNumber = 0; lineNumber < MaximumLinesToRead; lineNumber++)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                break;
            }
            var reading = ScaleLineParser.Parse(line, scale.UnitCode);
            if (reading is null)
            {
                continue;
            }
            if (reading.IsStable)
            {
                return reading;
            }
            lastUnstable = reading;
            if (scale.Protocol == ScaleProtocol.Sics)
            {
                // Ask again: the answer to the first request came while the weight was still moving.
                var again = Encoding.ASCII.GetBytes("SI\r\n");
                await stream.WriteAsync(again, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
        }
        return lastUnstable
            ?? throw new ConflictException($"Scale {scale.Code} sent no readable weight.");
    }
}
