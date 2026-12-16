using MES.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Persistence;

internal static class IdentityModel
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<MesUser>(e =>
        {
            e.ToTable("Users", Schemas.Security);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.DisplayName).HasMaxLength(150);
            e.Property(x => x.CreatedBy).HasMaxLength(256);
            e.Property(x => x.ModifiedBy).HasMaxLength(256);
            e.HasIndex(x => x.TenantId);
        });
        b.Entity<MesRole>(e =>
        {
            e.ToTable("Roles", Schemas.Security);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Description).HasMaxLength(500);
            // Identity's default index makes role names globally unique; scope them to the tenant instead.
            e.HasIndex(x => x.NormalizedName).HasDatabaseName("RoleNameIndex").IsUnique(false);
            e.HasIndex(x => new { x.TenantId, x.NormalizedName }).IsUnique();
        });
        b.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", Schemas.Security);
        b.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", Schemas.Security);
        b.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", Schemas.Security);
        b.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", Schemas.Security);
        b.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", Schemas.Security);
    }
}
