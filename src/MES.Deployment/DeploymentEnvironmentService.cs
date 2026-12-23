using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Deployment;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment;

public interface IDeploymentEnvironmentService
{
    Task<IReadOnlyList<EnvironmentDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<EnvironmentDto> CreateAsync(EnvironmentRequest request, CancellationToken cancellationToken = default);
    Task<EnvironmentDto> UpdateAsync(Guid environmentId, EnvironmentRequest request, CancellationToken cancellationToken = default);
    Task<EnvironmentDto> SetActiveAsync(Guid environmentId, bool isActive, CancellationToken cancellationToken = default);
}

/// <summary>Registers the places packages are deployed on: this system, and other sites or stages.</summary>
internal sealed class DeploymentEnvironmentService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    DeploymentSite site) : IDeploymentEnvironmentService
{
    public async Task<IReadOnlyList<EnvironmentDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        await site.LocalEnvironmentAsync(cancellationToken);
        var environments = await db.DeploymentEnvironments
            .AsNoTracking()
            .OrderBy(environment => environment.Kind)
            .ThenBy(environment => environment.Code)
            .ToListAsync(cancellationToken);
        return environments.Select(ToDto).ToList();
    }

    public async Task<EnvironmentDto> CreateAsync(EnvironmentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var environment = new DeploymentEnvironment(
            request.Code,
            request.Name,
            request.Kind,
            request.SiteName,
            request.Region,
            request.Address,
            request.SecretName,
            isLocal: false,
            request.IsPrimary,
            request.RequiresApproval);
        if (await db.DeploymentEnvironments.AnyAsync(existing => existing.Code == environment.Code, cancellationToken))
        {
            throw new ConflictException($"An environment with code {environment.Code} already exists.");
        }
        db.DeploymentEnvironments.Add(environment);
        audit.Record(AuditAction.Created, nameof(DeploymentEnvironment), environment.Id.ToString(), $"Registered environment {environment.Code} ({environment.Kind})");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(environment);
    }

    public async Task<EnvironmentDto> UpdateAsync(Guid environmentId, EnvironmentRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var environment = await LoadAsync(environmentId, cancellationToken);
        environment.Change(
            request.Name,
            request.Kind,
            request.SiteName,
            request.Region,
            request.Address,
            request.SecretName,
            request.IsPrimary,
            request.RequiresApproval);
        audit.Record(AuditAction.Updated, nameof(DeploymentEnvironment), environment.Id.ToString(), $"Changed environment {environment.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(environment);
    }

    public async Task<EnvironmentDto> SetActiveAsync(Guid environmentId, bool isActive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        var environment = await LoadAsync(environmentId, cancellationToken);
        environment.SetActive(isActive);
        audit.Record(AuditAction.Updated, nameof(DeploymentEnvironment), environment.Id.ToString(), $"Environment {environment.Code} {(isActive ? "switched on" : "switched off")}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(environment);
    }

    internal static EnvironmentDto ToDto(DeploymentEnvironment environment)
    {
        return new EnvironmentDto(
            environment.Id,
            environment.Code,
            environment.Name,
            environment.Kind,
            environment.SiteName,
            environment.Region,
            environment.Address,
            environment.SecretName,
            environment.IsLocal,
            environment.IsPrimary,
            environment.RequiresApproval,
            environment.IsActive,
            environment.LastNotificationAtUtc);
    }

    private async Task<DeploymentEnvironment> LoadAsync(Guid environmentId, CancellationToken cancellationToken)
    {
        return await db.DeploymentEnvironments.FirstOrDefaultAsync(environment => environment.Id == environmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentEnvironment), environmentId);
    }
}
