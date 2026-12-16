using Microsoft.AspNetCore.Identity;

namespace MES.Infrastructure.Identity;

/// <summary>Login account. Lives in the security schema; belongs to exactly one tenant.</summary>
public class MesUser : IdentityUser<Guid>
{
    public MesUser()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public Guid TenantId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTimeOffset? LastLoginAtUtc { get; set; }
    public DateTimeOffset? PasswordChangedAtUtc { get; set; }
}

/// <summary>Role within a tenant. Permissions are stored as role claims of type <c>mes:permission</c>.</summary>
public class MesRole : IdentityRole<Guid>
{
    public MesRole()
    {
        Id = Guid.CreateVersion7();
    }

    public MesRole(string name) : this()
    {
        Name = name;
    }

    public Guid TenantId { get; set; }
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; }
}
