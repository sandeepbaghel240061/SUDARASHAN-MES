using MES.Domain.Common;

namespace MES.Domain.Organization;

/// <summary>Top-level isolation boundary. Every business row carries a TenantId.</summary>
public class Tenant : AuditableEntity
{
    private Tenant() { }

    public Tenant(string code, string name)
    {
        Code = Guard.Code(code);
        Name = Guard.Required(name, "Name");
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public bool IsActive { get; private set; }
}
