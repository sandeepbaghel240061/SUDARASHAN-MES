using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>One design item inside a package: its identity, the content hash and the content itself as JSON.</summary>
public sealed record PackageItem(
    DeploymentItemKind Kind,
    string Code,
    string Name,
    string ContentHash,
    string ContentJson);

/// <summary>A build of another project that must be deployed first.</summary>
public sealed record PackageRequirement(string ProjectCode, int BuildNumber);

/// <summary>
/// What is inside a package file. The checksum is calculated over the content written in one fixed form, so the
/// same content always has the same checksum on every system.
/// </summary>
public sealed record PackageContent(
    string Format,
    string ProjectCode,
    string ProjectName,
    string? ProjectDescription,
    int BuildNumber,
    PackageGenerationMethod Method,
    string SourceSite,
    DateTimeOffset CreatedAtUtc,
    string CreatedBy,
    string? CaseReference,
    string? Note,
    IReadOnlyList<PackageItem> Items,
    IReadOnlyList<PackageRequirement> Requirements)
{
    public const string CurrentFormat = "sudarashan-gpm-package/1";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = false,
    };

    public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);

    public static PackageContent FromJson(string json)
    {
        PackageContent? content;
        try
        {
            content = JsonSerializer.Deserialize<PackageContent>(json, SerializerOptions);
        }
        catch (JsonException)
        {
            throw new DomainException("The package content is not valid.");
        }
        if (content is null || content.Format != CurrentFormat)
        {
            throw new DomainException($"The package format is not supported. Expected {CurrentFormat}.");
        }
        return content;
    }

    public static string ChecksumOf(string contentJson)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(contentJson));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

/// <summary>Content hash of an item, the same on every system for the same content.</summary>
public static class ItemHash
{
    public static string Of(string canonicalContentJson)
    {
        return PackageContent.ChecksumOf(canonicalContentJson);
    }
}
