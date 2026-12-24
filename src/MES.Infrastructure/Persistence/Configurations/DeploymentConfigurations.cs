using MES.Domain.Deployment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- gpm schema (Global Process Manager: projects, packages, deployments) ---------------------------

internal sealed class DeploymentEnvironmentConfiguration : IEntityTypeConfiguration<DeploymentEnvironment>
{
    public void Configure(EntityTypeBuilder<DeploymentEnvironment> builder)
    {
        Cfg.Coded(builder, "Environments", Schemas.Deployment);
        builder.Property(environment => environment.Name).HasMaxLength(200).IsRequired();
        builder.Property(environment => environment.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(environment => environment.SiteName).HasMaxLength(100);
        builder.Property(environment => environment.Region).HasMaxLength(100);
        builder.Property(environment => environment.Address).HasMaxLength(500);
        builder.Property(environment => environment.SecretName).HasMaxLength(100);
    }
}

internal sealed class EnvironmentBuildConfiguration : IEntityTypeConfiguration<EnvironmentBuild>
{
    public void Configure(EntityTypeBuilder<EnvironmentBuild> builder)
    {
        builder.ToTable("EnvironmentBuilds", Schemas.Deployment);
        Cfg.Auditable(builder);
        builder.Property(build => build.ProjectCode).HasMaxLength(50).IsRequired();
        builder.Property(build => build.DeployedBy).HasMaxLength(200).IsRequired();
        builder.HasIndex("TenantId", nameof(EnvironmentBuild.EnvironmentId), nameof(EnvironmentBuild.ProjectCode))
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DeployedItemConfiguration : IEntityTypeConfiguration<DeployedItem>
{
    public void Configure(EntityTypeBuilder<DeployedItem> builder)
    {
        builder.ToTable("DeployedItems", Schemas.Deployment);
        Cfg.Auditable(builder);
        builder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(item => item.ItemCode).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ContentHash).HasMaxLength(100).IsRequired();
        builder.Property(item => item.ProjectCode).HasMaxLength(50).IsRequired();
        builder.Property(item => item.SourceSite).HasMaxLength(50).IsRequired();
        builder.HasIndex("TenantId", nameof(DeployedItem.Kind), nameof(DeployedItem.ItemCode))
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DeploymentProjectConfiguration : IEntityTypeConfiguration<DeploymentProject>
{
    public void Configure(EntityTypeBuilder<DeploymentProject> builder)
    {
        Cfg.Coded(builder, "Projects", Schemas.Deployment);
        builder.Property(project => project.Name).HasMaxLength(200).IsRequired();
        builder.Property(project => project.Description).HasMaxLength(1000);
        builder.Property(project => project.FolderPath).HasMaxLength(300);
        builder.Property(project => project.OwnerSiteCode).HasMaxLength(50).IsRequired();
        builder.HasMany(project => project.Items).WithOne().HasForeignKey(item => item.DeploymentProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(project => project.Requirements).WithOne().HasForeignKey(requirement => requirement.DeploymentProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(project => project.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(project => project.Requirements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class DeploymentProjectItemConfiguration : IEntityTypeConfiguration<DeploymentProjectItem>
{
    public void Configure(EntityTypeBuilder<DeploymentProjectItem> builder)
    {
        builder.ToTable("ProjectItems", Schemas.Deployment);
        builder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(item => item.ItemCode).HasMaxLength(50).IsRequired();
        builder.Property(item => item.ItemName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.LastPackagedHash).HasMaxLength(100);
        builder.HasIndex(item => new { item.DeploymentProjectId, item.Kind, item.ItemCode }).IsUnique();
    }
}

internal sealed class DeploymentProjectRequirementConfiguration : IEntityTypeConfiguration<DeploymentProjectRequirement>
{
    public void Configure(EntityTypeBuilder<DeploymentProjectRequirement> builder)
    {
        builder.ToTable("ProjectRequirements", Schemas.Deployment);
        builder.Property(requirement => requirement.RequiredProjectCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(requirement => new { requirement.DeploymentProjectId, requirement.RequiredProjectCode }).IsUnique();
    }
}

internal sealed class DeploymentPackageConfiguration : IEntityTypeConfiguration<DeploymentPackage>
{
    public void Configure(EntityTypeBuilder<DeploymentPackage> builder)
    {
        builder.ToTable("Packages", Schemas.Deployment);
        Cfg.Auditable(builder);
        builder.Property(package => package.ProjectCode).HasMaxLength(50).IsRequired();
        builder.Property(package => package.ProjectName).HasMaxLength(200).IsRequired();
        builder.Property(package => package.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(package => package.Origin).HasConversion<string>().HasMaxLength(20);
        builder.Property(package => package.SourceSite).HasMaxLength(50).IsRequired();
        builder.Property(package => package.ContentJson).IsRequired();
        builder.Property(package => package.Checksum).HasMaxLength(100).IsRequired();
        builder.Property(package => package.CaseReference).HasMaxLength(100);
        builder.Property(package => package.Note).HasMaxLength(1000);
        builder.Property(package => package.PackageCreatedBy).HasMaxLength(200).IsRequired();
        builder.HasMany(package => package.Dependencies).WithOne().HasForeignKey(dependency => dependency.DeploymentPackageId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(package => package.Dependencies).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(DeploymentPackage.ProjectCode), nameof(DeploymentPackage.BuildNumber), nameof(DeploymentPackage.SourceSite))
            .IsUnique()
            .HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class DeploymentPackageDependencyConfiguration : IEntityTypeConfiguration<DeploymentPackageDependency>
{
    public void Configure(EntityTypeBuilder<DeploymentPackageDependency> builder)
    {
        builder.ToTable("PackageDependencies", Schemas.Deployment);
        builder.Property(dependency => dependency.RequiredProjectCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(dependency => new { dependency.DeploymentPackageId, dependency.RequiredProjectCode, dependency.RequiredBuildNumber }).IsUnique();
    }
}

internal sealed class DeploymentActionConfiguration : IEntityTypeConfiguration<DeploymentAction>
{
    public void Configure(EntityTypeBuilder<DeploymentAction> builder)
    {
        builder.ToTable("Actions", Schemas.Deployment);
        Cfg.Auditable(builder);
        builder.Property(action => action.ProjectCode).HasMaxLength(50).IsRequired();
        builder.Property(action => action.EnvironmentCode).HasMaxLength(50).IsRequired();
        builder.Property(action => action.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(action => action.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(action => action.OptionsJson).IsRequired();
        builder.Property(action => action.RequestedBy).HasMaxLength(200).IsRequired();
        builder.Property(action => action.DecidedBy).HasMaxLength(200);
        builder.Property(action => action.DecisionComment).HasMaxLength(1000);
        builder.Property(action => action.ErrorDescription).HasMaxLength(1000);
        builder.Property(action => action.RemoteReference).HasMaxLength(200);
        builder.Ignore(action => action.IsWaiting);
        builder.HasMany(action => action.Results).WithOne().HasForeignKey(result => result.DeploymentActionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(action => action.Results).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(DeploymentAction.EnvironmentId), nameof(DeploymentAction.ProjectCode), nameof(DeploymentAction.RequestedAtUtc));
        builder.HasIndex("TenantId", nameof(DeploymentAction.Status), nameof(DeploymentAction.ScheduledForUtc));
        builder.HasIndex(action => action.DeploymentPackageId);
    }
}

internal sealed class DeploymentItemResultConfiguration : IEntityTypeConfiguration<DeploymentItemResult>
{
    public void Configure(EntityTypeBuilder<DeploymentItemResult> builder)
    {
        builder.ToTable("ItemResults", Schemas.Deployment);
        builder.Property(result => result.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(result => result.ItemCode).HasMaxLength(50).IsRequired();
        builder.Property(result => result.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(result => result.Message).HasMaxLength(500).IsRequired();
        builder.HasIndex(result => result.DeploymentActionId);
    }
}

internal sealed class ManagedServiceConfiguration : IEntityTypeConfiguration<ManagedService>
{
    public void Configure(EntityTypeBuilder<ManagedService> builder)
    {
        Cfg.Coded(builder, "Services", Schemas.Deployment);
        builder.Property(service => service.Name).HasMaxLength(200).IsRequired();
        builder.Property(service => service.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(service => service.BaseAddress).HasMaxLength(500).IsRequired();
        builder.Property(service => service.HealthPath).HasMaxLength(200).IsRequired();
        builder.Property(service => service.SecretName).HasMaxLength(100);
        builder.Property(service => service.Health).HasConversion<string>().HasMaxLength(20);
        builder.Property(service => service.Version).HasMaxLength(100);
        builder.Property(service => service.LastError).HasMaxLength(500);
        builder.Property(service => service.ReportedBuilds).HasMaxLength(4000);
        builder.Property(service => service.LastPushResult).HasMaxLength(500);
    }
}

internal sealed class ServiceEventConfiguration : IEntityTypeConfiguration<ServiceEvent>
{
    public void Configure(EntityTypeBuilder<ServiceEvent> builder)
    {
        builder.ToTable("ServiceEvents", Schemas.Deployment);
        Cfg.Auditable(builder);
        builder.Property(serviceEvent => serviceEvent.Kind).HasMaxLength(30).IsRequired();
        builder.Property(serviceEvent => serviceEvent.Message).HasMaxLength(500).IsRequired();
        builder.HasIndex("TenantId", nameof(ServiceEvent.ServiceId), nameof(ServiceEvent.OccurredAtUtc));
    }
}
