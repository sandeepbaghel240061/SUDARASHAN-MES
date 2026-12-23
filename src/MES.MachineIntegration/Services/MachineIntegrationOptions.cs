using System.Security.Cryptography;
using System.Text;

namespace MES.MachineIntegration.Services;

/// <summary>Settings of the machine integration module (configuration section "MachineIntegration").</summary>
public sealed class MachineIntegrationOptions
{
    public const string Section = "MachineIntegration";

    /// <summary>Allow simulator connections. Only for development and test environments.</summary>
    public bool AllowSimulatedMachines { get; set; }

    /// <summary>A gateway that has not reported for this long is shown offline and its machines as Offline.</summary>
    public int GatewayOfflineAfterSeconds { get; set; } = 90;

    public int UploadIntervalMilliseconds { get; set; } = 1000;
    public int MaximumSamplesPerUpload { get; set; } = 5000;
    public int ConfigurationCheckSeconds { get; set; } = 30;

    /// <summary>A tag write not carried out within this time is cancelled (a late write could be unsafe).</summary>
    public int WriteCommandLifetimeSeconds { get; set; } = 60;

    /// <summary>
    /// Days of machine history (tag values, state periods, events, cleared alarms) kept in the live production
    /// database. Older history moves to the historical database when one is configured (connection "MesArchive").
    /// </summary>
    public int LiveHistoryDays { get; set; } = 7;

    /// <summary>Without a historical database, tag history older than this is deleted.</summary>
    public int TagHistoryRetentionDays { get; set; } = 90;
    /// <summary>Without a historical database, machine events older than this are deleted.</summary>
    public int EventRetentionDays { get; set; } = 365;

    /// <summary>Rows moved to the historical database per batch.</summary>
    public int ArchiveBatchSize { get; set; } = 5000;

    /// <summary>Runs Andon escalation, offline detection, history archiving and e-mail in this host. Enable in one host only.</summary>
    public bool RunHousekeeping { get; set; }

    public int HousekeepingIntervalSeconds { get; set; } = 30;

    /// <summary>Settings of the Machine Integrator (action groups and actions).</summary>
    public IntegratorOptions Integrator { get; set; } = new();
}

/// <summary>Settings of the Machine Integrator, section "MachineIntegration:Integrator".</summary>
public sealed class IntegratorOptions
{
    /// <summary>
    /// Runs the action processor (interval triggers, start-up and shut-down triggers, the action queue) in this host.
    /// Enable in exactly one host. When not set, it follows MachineIntegration:RunHousekeeping.
    /// </summary>
    public bool? RunProcessor { get; set; }

    public int ProcessorIntervalSeconds { get; set; } = 1;

    /// <summary>The folder where Log to file actions write. Relative paths start at the host's content folder.</summary>
    public string LogDirectory { get; set; } = "integrator-logs";

    /// <summary>A point change older than this (a value replayed after an outage) does not trigger action groups.</summary>
    public int MaximumTriggerAgeSeconds { get; set; } = 60;

    /// <summary>A queued action that is not persistent is dropped when it waited longer than this.</summary>
    public int NonPersistentExpirySeconds { get; set; } = 300;

    /// <summary>Most action runs carried out in one processor round.</summary>
    public int MaximumRunsPerRound { get; set; } = 50;

    /// <summary>Finished runs stay this many days in the live database, then move to the historical database.</summary>
    public int LiveExecutionDays { get; set; } = 7;

    /// <summary>Without a historical database, finished runs older than this many days are deleted.</summary>
    public int ExecutionRetentionDays { get; set; } = 90;
}

/// <summary>
/// Gateway keys: "{gateway id}.{random secret}". Only the SHA-256 hash is stored; comparison is constant-time.
/// </summary>
public static class GatewayKeys
{
    public static string Generate(Guid gatewayId)
    {
        var secretBytes = RandomNumberGenerator.GetBytes(32);
        var secret = Convert.ToBase64String(secretBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return gatewayId.ToString("N") + "." + secret;
    }

    public static string Hash(string key)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hashBytes);
    }

    public static bool TryGetGatewayId(string? key, out Guid gatewayId)
    {
        gatewayId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }
        var separatorIndex = key.IndexOf('.');
        if (separatorIndex <= 0)
        {
            return false;
        }
        return Guid.TryParseExact(key[..separatorIndex], "N", out gatewayId);
    }

    public static bool Matches(string key, string? storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }
        var actualHash = Encoding.ASCII.GetBytes(Hash(key));
        var expectedHash = Encoding.ASCII.GetBytes(storedHash);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}

/// <summary>Live push of machine and Andon changes (SignalR in the API host; nothing elsewhere).</summary>
public interface ILiveUpdatePublisher
{
    Task MachineChangedAsync(Guid machineId, CancellationToken cancellationToken = default);
    Task AlarmChangedAsync(Guid machineId, Guid alarmId, CancellationToken cancellationToken = default);
    Task AndonChangedAsync(Guid andonCallId, CancellationToken cancellationToken = default);
}

internal sealed class NoLiveUpdates : ILiveUpdatePublisher
{
    public Task MachineChangedAsync(Guid machineId, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task AlarmChangedAsync(Guid machineId, Guid alarmId, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task AndonChangedAsync(Guid andonCallId, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
