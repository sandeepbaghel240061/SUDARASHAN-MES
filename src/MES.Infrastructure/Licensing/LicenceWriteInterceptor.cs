using System.Security.Claims;
using MES.Application.Licensing;
using MES.Infrastructure.Security;
using MES.Licensing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MES.Infrastructure.Licensing;

/// <summary>
/// When the licence has ended (and the grace period is over) a signed-in person cannot change business data, whether
/// the change comes through the API or through the portal: this guard sits at the one place that both use, the
/// database context. It never touches background work, start-up and sign-in (no signed-in person there), and it lets
/// security records (sessions, sign-in attempts, audit trail) and machine data coming from gateways through, so
/// nobody is locked out and nothing that the machines report is lost. It never deletes or hides anything.
/// </summary>
internal sealed class LicenceWriteInterceptor(ILicenceProvider licenceProvider, IPrincipalAccessor principalAccessor)
    : SaveChangesInterceptor
{
    private static readonly HashSet<string> EntityNamesAlwaysWritable = new(StringComparer.Ordinal)
    {
        "UserSession", "LoginAttempt", "AuditEntry", "UserNotification",
        "EdgeGateway", "EdgeGatewayStatus", "EdgeBatchReceipt", "ConnectionStatus", "TagSnapshot", "TagSample",
        "MachineStatus", "MachineStateRecord", "MachineAlarm", "MachineEvent",
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Check(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Check(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Check(DbContext? context)
    {
        if (context is null)
        {
            return;
        }
        var status = licenceProvider.Current;
        if (status.Mode != LicenceMode.ReadOnly)
        {
            return;
        }
        if (principalAccessor.Principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }
            if (IsAlwaysWritable(entry.Metadata.ClrType))
            {
                continue;
            }
            throw new LicenceLimitException("licence.read_only", status.Message);
        }
    }

    private static bool IsAlwaysWritable(Type entityType)
    {
        if (EntityNamesAlwaysWritable.Contains(entityType.Name))
        {
            return true;
        }
        // Users, roles and their links (ASP.NET Core Identity) so that administrators can still manage access.
        var fullName = entityType.FullName ?? "";
        return fullName.StartsWith("Microsoft.AspNetCore.Identity.", StringComparison.Ordinal)
               || entityType.Name is "MesUser" or "MesRole" or "RolePermission" or "UserRoleAssignment";
    }
}
