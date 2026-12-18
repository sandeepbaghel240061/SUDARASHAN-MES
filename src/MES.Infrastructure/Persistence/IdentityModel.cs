using MES.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MES.Infrastructure.Persistence;

internal static class IdentityModel
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MesUser>(entityBuilder =>
        {
            entityBuilder.ToTable("Users", Schemas.Security);
            entityBuilder.Property(mesUser => mesUser.Id).ValueGeneratedNever();
            entityBuilder.Property(mesUser => mesUser.DisplayName).HasMaxLength(150);
            entityBuilder.Property(mesUser => mesUser.CreatedBy).HasMaxLength(256);
            entityBuilder.Property(mesUser => mesUser.ModifiedBy).HasMaxLength(256);
            entityBuilder.HasIndex(mesUser => mesUser.TenantId);
        });
        modelBuilder.Entity<MesRole>(entityBuilder =>
        {
            entityBuilder.ToTable("Roles", Schemas.Security);
            entityBuilder.Property(mesRole => mesRole.Id).ValueGeneratedNever();
            entityBuilder.Property(mesRole => mesRole.Description).HasMaxLength(500);
            // Identity's default index makes role names globally unique; scope them to the tenant instead.
            entityBuilder.HasIndex(mesRole => mesRole.NormalizedName).HasDatabaseName("RoleNameIndex").IsUnique(false);
            entityBuilder.HasIndex(mesRole => new { mesRole.TenantId, mesRole.NormalizedName }).IsUnique();
        });
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", Schemas.Security);
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", Schemas.Security);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", Schemas.Security);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", Schemas.Security);
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", Schemas.Security);
    }
}
