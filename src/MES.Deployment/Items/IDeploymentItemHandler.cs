using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Domain.Deployment;

namespace MES.Deployment.Items;

/// <summary>A reference from one item to another that it needs (for example a rule that starts a process).</summary>
internal sealed record ItemReference(DeploymentItemKind Kind, string Code);

/// <summary>What deploying one item did, with the state before for a later rollback.</summary>
internal sealed record ItemApplyResult(ItemOutcome Outcome, string Message, string? PreviousStateJson);

/// <summary>
/// Knows one kind of design item: how to read it for a package, how to compare it, how to put it in place and how
/// to put it back. A new kind of item is added by writing a handler and registering it; the rest of the Global
/// Process Manager does not change.
/// </summary>
internal interface IDeploymentItemHandler
{
    DeploymentItemKind Kind { get; }

    /// <summary>Items that can be added to a project, for the item picker.</summary>
    Task<IReadOnlyList<ItemSummaryDto>> SearchAsync(string? search, int maximumCount, CancellationToken cancellationToken);

    /// <summary>The name of an item on this system, or null when it does not exist.</summary>
    Task<string?> FindNameAsync(string code, CancellationToken cancellationToken);

    /// <summary>The item as it goes into a package. Null when it does not exist; throws when it exists but cannot be deployed yet.</summary>
    Task<PackageItem?> ExportAsync(string code, CancellationToken cancellationToken);

    /// <summary>The hash of what this system has now, the same way a package item is hashed. Null when it does not exist.</summary>
    Task<string?> CurrentHashAsync(string code, CancellationToken cancellationToken);

    /// <summary>The items this item needs in order to work.</summary>
    Task<IReadOnlyList<ItemReference>> ReferencesAsync(string code, CancellationToken cancellationToken);

    /// <summary>Lists in words how the package item differs from what this system has now.</summary>
    Task<IReadOnlyList<string>> DifferencesAsync(PackageItem item, CancellationToken cancellationToken);

    /// <summary>Checks the package item can be deployed here, before anything is changed. Returns the problem text or null.</summary>
    Task<string?> CheckAsync(PackageItem item, CancellationToken cancellationToken);

    /// <summary>Puts the item in place. Changes are saved by the caller.</summary>
    Task<ItemApplyResult> ApplyAsync(PackageItem item, string deployer, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Puts the item back to the state kept before the deployment. Changes are saved by the caller.</summary>
    Task<string> RestoreAsync(string code, string? previousStateJson, string deployer, DateTimeOffset now, CancellationToken cancellationToken);
}

internal static class ItemJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options)
        ?? throw new JsonException("The item content is empty.");
}
