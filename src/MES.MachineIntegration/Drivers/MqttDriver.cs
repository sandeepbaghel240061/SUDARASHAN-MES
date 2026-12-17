using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Logging;
using MQTTnet;
using MQTTnet.Protocol;

namespace MES.MachineIntegration.Drivers;

/// <summary>
/// MQTT driver: subscribes to the topics of the tags and keeps the last payload of each topic. Tag address:
/// "topic" (the payload is the value) or "topic#property.path" (a property of a JSON payload). Writable tags publish
/// the value to their topic. Options: clientId, userName, passwordEnvironmentVariable, useTls (false),
/// qualityOfService (1), retainWrites (false), staleAfterSeconds (0 = never stale).
/// </summary>
public sealed class MqttDriver : IProtocolDriver
{
    private readonly EdgeConnectionDefinition _connection;
    private readonly ILogger<MqttDriver> _logger;
    private readonly DriverOptions _options;
    private readonly ConcurrentDictionary<string, (string Payload, DateTimeOffset ReceivedAtUtc)> _lastPayloadByTopic = new();
    private readonly HashSet<string> _subscribedTopics = [];
    private IMqttClient? _client;

    public MqttDriver(EdgeConnectionDefinition connection, ILogger<MqttDriver> logger)
    {
        _connection = connection;
        _logger = logger;
        _options = new DriverOptions(connection.OptionsJson);
    }

    public bool IsConnected => _client?.IsConnected == true;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await DisposeClientAsync();
        var clientFactory = new MqttClientFactory();
        var client = clientFactory.CreateMqttClient();
        client.ApplicationMessageReceivedAsync += eventArguments =>
        {
            var topic = eventArguments.ApplicationMessage.Topic;
            var payload = Encoding.UTF8.GetString(eventArguments.ApplicationMessage.Payload);
            _lastPayloadByTopic[topic] = (payload, DateTimeOffset.UtcNow);
            return Task.CompletedTask;
        };

        var clientId = _options.GetString("clientId") ?? $"mes-edge-{_connection.Code}-{Guid.NewGuid():N}"[..40];
        var optionsBuilder = new MqttClientOptionsBuilder()
            .WithTcpServer(_connection.Endpoint, _connection.Port ?? 1883)
            .WithClientId(clientId)
            .WithTimeout(TimeSpan.FromMilliseconds(_connection.TimeoutMilliseconds))
            .WithCleanSession(true);
        var userName = _options.GetString("userName");
        if (!string.IsNullOrWhiteSpace(userName))
        {
            optionsBuilder = optionsBuilder.WithCredentials(
                userName,
                _options.GetSecretFromEnvironment("passwordEnvironmentVariable"));
        }
        if (_options.GetBool("useTls", false))
        {
            optionsBuilder = optionsBuilder.WithTlsOptions(tlsOptions => tlsOptions.UseTls());
        }

        try
        {
            await client.ConnectAsync(optionsBuilder.Build(), cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            client.Dispose();
            throw new DriverConnectionException(
                $"Cannot connect to MQTT broker {_connection.Endpoint}: {exception.Message}",
                exception);
        }
        _client = client;
        _subscribedTopics.Clear();
    }

    public async Task<IReadOnlyList<DriverReading>> ReadAsync(
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        var client = _client;
        if (client is null || !client.IsConnected)
        {
            throw new DriverConnectionException("The MQTT connection was lost.");
        }
        await SubscribeMissingTopicsAsync(client, tags, cancellationToken);

        var staleAfterSeconds = _options.GetInt("staleAfterSeconds", 0);
        var now = DateTimeOffset.UtcNow;
        var readings = new List<DriverReading>(tags.Count);
        foreach (var tag in tags)
        {
            var (topic, propertyPath) = JsonValuePath.Split(tag.Address);
            if (!_lastPayloadByTopic.TryGetValue(topic, out var lastMessage))
            {
                // Nothing published on the topic yet: no reading (not an error).
                continue;
            }
            string? value;
            if (propertyPath is null)
            {
                value = lastMessage.Payload;
            }
            else
            {
                try
                {
                    using var document = JsonDocument.Parse(lastMessage.Payload);
                    value = JsonValuePath.Read(document.RootElement, propertyPath);
                }
                catch (JsonException)
                {
                    readings.Add(DriverReading.Bad(tag.TagId, lastMessage.ReceivedAtUtc, "The payload is not JSON."));
                    continue;
                }
            }
            if (value is null)
            {
                readings.Add(DriverReading.Bad(tag.TagId, lastMessage.ReceivedAtUtc, $"No property {propertyPath} in the payload."));
                continue;
            }
            var quality = TagQuality.Good;
            if (staleAfterSeconds > 0 && (now - lastMessage.ReceivedAtUtc).TotalSeconds > staleAfterSeconds)
            {
                quality = TagQuality.Uncertain;
            }
            readings.Add(new DriverReading(tag.TagId, value, quality, lastMessage.ReceivedAtUtc));
        }
        return readings;
    }

    public async Task WriteAsync(EdgeTagDefinition tag, string rawValue, CancellationToken cancellationToken)
    {
        var client = _client;
        if (client is null || !client.IsConnected)
        {
            throw new DriverConnectionException("The MQTT connection was lost.");
        }
        var (topic, _) = JsonValuePath.Split(tag.Address);
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(rawValue)
            .WithQualityOfServiceLevel(QualityOfService())
            .WithRetainFlag(_options.GetBool("retainWrites", false))
            .Build();
        var result = await client.PublishAsync(message, cancellationToken);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"The broker rejected the publish to {topic}: {result.ReasonString}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeClientAsync();
    }

    private async Task SubscribeMissingTopicsAsync(
        IMqttClient client,
        IReadOnlyList<EdgeTagDefinition> tags,
        CancellationToken cancellationToken)
    {
        var subscribeBuilder = new MqttClientSubscribeOptionsBuilder();
        var newTopics = new List<string>();
        foreach (var tag in tags)
        {
            var isReadable = tag.Access is TagAccess.Read or TagAccess.ReadWrite;
            if (!isReadable)
            {
                continue;
            }
            var (topic, _) = JsonValuePath.Split(tag.Address);
            if (_subscribedTopics.Contains(topic) || newTopics.Contains(topic))
            {
                continue;
            }
            newTopics.Add(topic);
            subscribeBuilder = subscribeBuilder.WithTopicFilter(topic, QualityOfService());
        }
        if (newTopics.Count == 0)
        {
            return;
        }
        await client.SubscribeAsync(subscribeBuilder.Build(), cancellationToken);
        foreach (var topic in newTopics)
        {
            _subscribedTopics.Add(topic);
        }
        _logger.LogInformation(
            "Connection {Connection}: subscribed to {Count} MQTT topics",
            _connection.Code,
            newTopics.Count);
    }

    private MqttQualityOfServiceLevel QualityOfService()
    {
        var level = _options.GetInt("qualityOfService", 1);
        switch (level)
        {
            case 0:
                return MqttQualityOfServiceLevel.AtMostOnce;
            case 2:
                return MqttQualityOfServiceLevel.ExactlyOnce;
            default:
                return MqttQualityOfServiceLevel.AtLeastOnce;
        }
    }

    private async Task DisposeClientAsync()
    {
        var client = _client;
        _client = null;
        if (client is null)
        {
            return;
        }
        try
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync();
            }
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "MQTT disconnect of {Connection} failed", _connection.Code);
        }
        client.Dispose();
    }
}
