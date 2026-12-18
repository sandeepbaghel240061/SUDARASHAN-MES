using System.Globalization;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Logging;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace MES.MachineIntegration.Drivers;

/// <summary>
/// OPC UA client driver (OPC Foundation .NET Standard stack). Reads all tags of a poll in one Read service call and
/// writes with the Write service. Options: useSecurity (true: the most secure endpoint offered), userName and
/// passwordEnvironmentVariable (anonymous otherwise), autoAcceptUntrustedCertificates (false: trust the server
/// certificate by copying it into pki/trusted), pkiPath (default "pki" next to the gateway).
/// </summary>
public sealed class OpcUaDriver : IProtocolDriver
{
    private readonly EdgeConnectionDefinition _connection;
    private readonly ILogger<OpcUaDriver> _logger;
    private readonly DriverOptions _options;
    private ISession? _session;

    public OpcUaDriver(EdgeConnectionDefinition connection, ILogger<OpcUaDriver> logger)
    {
        _connection = connection;
        _logger = logger;
        _options = new DriverOptions(connection.OptionsJson);
    }

    public bool IsConnected => _session?.Connected == true;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await DisposeAsync();
        try
        {
            var configuration = await CreateConfigurationAsync();
            var useSecurity = _options.GetBool("useSecurity", true);
            var endpointDescription = CoreClientUtils.SelectEndpoint(
                configuration,
                _connection.Endpoint,
                useSecurity,
                _connection.TimeoutMilliseconds);
            var endpointConfiguration = EndpointConfiguration.Create(configuration);
            var endpoint = new ConfiguredEndpoint(null, endpointDescription, endpointConfiguration);

            IUserIdentity identity;
            var userName = _options.GetString("userName");
            if (string.IsNullOrWhiteSpace(userName))
            {
                identity = new UserIdentity(new AnonymousIdentityToken());
            }
            else
            {
                var password = _options.GetSecretFromEnvironment("passwordEnvironmentVariable") ?? string.Empty;
                identity = new UserIdentity(userName, System.Text.Encoding.UTF8.GetBytes(password));
            }

            _session = await DefaultSessionFactory.Instance.CreateAsync(
                configuration,
                endpoint,
                false,
                $"SUDARASHAN-MES edge {_connection.Code}",
                60_000,
                identity,
                null,
                cancellationToken);
        }
        catch (Exception exception) when (exception is ServiceResultException or IOException
            or System.Net.Sockets.SocketException)
        {
            throw new DriverConnectionException(
                $"Cannot connect to OPC UA server {_connection.Endpoint}: {exception.Message}",
                exception);
        }
    }

    public async Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        var session = _session;
        if (session is null || !session.Connected)
        {
            throw new DriverConnectionException("The OPC UA session is not connected.");
        }
        var nodesToRead = new ReadValueIdCollection();
        foreach (var tag in tags)
        {
            nodesToRead.Add(new ReadValueId
            {
                NodeId = NodeId.Parse(tag.Address),
                AttributeId = Attributes.Value,
            });
        }

        ReadResponse response;
        try
        {
            response = await session.ReadAsync(null, 0, TimestampsToReturn.Both, nodesToRead, cancellationToken);
        }
        catch (ServiceResultException exception)
        {
            throw new DriverConnectionException($"OPC UA read failed: {exception.Message}", exception);
        }

        var readings = new List<DriverReading>(tags.Count);
        for (var tagIndex = 0; tagIndex < tags.Count; tagIndex++)
        {
            var tag = tags[tagIndex];
            var dataValue = response.Results[tagIndex];
            var timestamp = ToTimestamp(dataValue);
            if (StatusCode.IsBad(dataValue.StatusCode))
            {
                readings.Add(DriverReading.Bad(tag.TagId, timestamp, $"OPC UA status {dataValue.StatusCode}"));
                continue;
            }
            TagQuality quality;
            if (StatusCode.IsUncertain(dataValue.StatusCode))
            {
                quality = TagQuality.Uncertain;
            }
            else
            {
                quality = TagQuality.Good;
            }
            readings.Add(new DriverReading(tag.TagId, ToText(dataValue.Value), quality, timestamp));
        }
        return readings;
    }

    public async Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken)
    {
        var session = _session;
        if (session is null || !session.Connected)
        {
            throw new DriverConnectionException("The OPC UA session is not connected.");
        }
        var writeValue = new WriteValue
        {
            NodeId = NodeId.Parse(tag.Address),
            AttributeId = Attributes.Value,
            Value = new DataValue(new Variant(ToTyped(rawValue, tag.DataType))),
        };
        var response = await session.WriteAsync(null, new WriteValueCollection { writeValue }, cancellationToken);
        var status = response.Results[0];
        if (StatusCode.IsBad(status))
        {
            throw new InvalidOperationException($"The OPC UA server rejected the write to {tag.Address}: {status}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        var session = _session;
        _session = null;
        if (session is null)
        {
            return;
        }
        try
        {
            await session.CloseAsync();
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "Closing the OPC UA session of {Connection} failed", _connection.Code);
        }
        session.Dispose();
    }

    private async Task<ApplicationConfiguration> CreateConfigurationAsync()
    {
        var pkiPath = _options.GetString("pkiPath") ?? Path.Combine(AppContext.BaseDirectory, "pki");
        var autoAccept = _options.GetBool("autoAcceptUntrustedCertificates", false);
        var hostName = System.Net.Dns.GetHostName();
        var configuration = new ApplicationConfiguration
        {
            ApplicationName = "SUDARASHAN-MES Edge Gateway",
            ApplicationUri = $"urn:{hostName}:SUDARASHAN-MES:EdgeGateway",
            ApplicationType = ApplicationType.Client,
            SecurityConfiguration = new SecurityConfiguration
            {
                ApplicationCertificate = new CertificateIdentifier
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(pkiPath, "own"),
                    SubjectName = $"CN=SUDARASHAN-MES Edge Gateway, DC={hostName}",
                },
                TrustedIssuerCertificates = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(pkiPath, "issuer"),
                },
                TrustedPeerCertificates = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(pkiPath, "trusted"),
                },
                RejectedCertificateStore = new CertificateTrustList
                {
                    StoreType = CertificateStoreType.Directory,
                    StorePath = Path.Combine(pkiPath, "rejected"),
                },
                AutoAcceptUntrustedCertificates = autoAccept,
                AddAppCertToTrustedStore = false,
            },
            TransportConfigurations = new TransportConfigurationCollection(),
            TransportQuotas = new TransportQuotas { OperationTimeout = _connection.TimeoutMilliseconds },
            ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60_000 },
        };
        await configuration.ValidateAsync(ApplicationType.Client);

        var application = new ApplicationInstance
        {
            ApplicationName = configuration.ApplicationName,
            ApplicationType = ApplicationType.Client,
            ApplicationConfiguration = configuration,
        };
        await application.CheckApplicationInstanceCertificatesAsync(false);
        if (autoAccept)
        {
            configuration.CertificateValidator.CertificateValidation += (_, eventArguments) =>
            {
                eventArguments.Accept = true;
            };
        }
        return configuration;
    }

    private static DateTimeOffset ToTimestamp(DataValue dataValue)
    {
        var sourceTimestamp = dataValue.SourceTimestamp;
        if (sourceTimestamp == DateTime.MinValue)
        {
            sourceTimestamp = dataValue.ServerTimestamp;
        }
        if (sourceTimestamp == DateTime.MinValue)
        {
            return DateTimeOffset.UtcNow;
        }
        return new DateTimeOffset(DateTime.SpecifyKind(sourceTimestamp, DateTimeKind.Utc));
    }

    private static string? ToText(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case bool booleanValue:
                return booleanValue ? "true" : "false";
            case float floatValue:
                return floatValue.ToString("R", CultureInfo.InvariantCulture);
            case double doubleValue:
                return doubleValue.ToString("R", CultureInfo.InvariantCulture);
            case IFormattable formattable:
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            default:
                return value.ToString();
        }
    }

    private static object ToTyped(string rawValue, TagDataType dataType)
    {
        var text = rawValue.Trim();
        switch (dataType)
        {
            case TagDataType.Boolean:
                return SignalProcessing.IsTrue(text);
            case TagDataType.Int16:
                return short.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.UInt16:
                return ushort.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.Int32:
                return int.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.UInt32:
                return uint.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.Int64:
                return long.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.Float32:
                return float.Parse(text, CultureInfo.InvariantCulture);
            case TagDataType.Float64:
                return double.Parse(text, CultureInfo.InvariantCulture);
            default:
                return rawValue;
        }
    }
}
