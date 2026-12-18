using MES.Domain.Common;

namespace MES.Domain.Machines;

/// <summary>
/// An edge gateway: the worker service installed next to the machines of a plant. It runs the protocol drivers,
/// buffers values while the MES is unreachable and forwards them when the connection returns. It authenticates
/// with a key whose SHA-256 hash is stored here; the key itself is shown once when it is issued.
/// </summary>
public class EdgeGateway : TenantEntity
{
    private EdgeGateway() { }

    public EdgeGateway(Guid plantId, string code, string name, string? description)
    {
        PlantId = plantId;
        Code = Guard.Code(code);
        Update(name, description);
    }

    public Guid PlantId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    /// <summary>Hex SHA-256 of the gateway key. Null until a key is issued.</summary>
    public string? KeyHash { get; private set; }
    public DateTimeOffset? KeyIssuedAtUtc { get; private set; }
    /// <summary>Raised whenever a connection, tag, alarm rule or handshake of the gateway changes.</summary>
    public int ConfigurationVersion { get; private set; } = 1;

    public void Update(string name, string? description)
    {
        Name = Guard.Required(name, "Name", 200);
        Description = Guard.Optional(description, "Description", 1000);
    }

    public void IssueKey(string keyHash, DateTimeOffset issuedAtUtc)
    {
        KeyHash = Guard.Required(keyHash, "Key hash", 128);
        KeyIssuedAtUtc = issuedAtUtc;
    }

    public void Enable()
    {
        IsEnabled = true;
        ConfigurationChanged();
    }

    public void Disable()
    {
        IsEnabled = false;
        ConfigurationChanged();
    }

    public void ConfigurationChanged()
    {
        ConfigurationVersion = ConfigurationVersion + 1;
    }
}
