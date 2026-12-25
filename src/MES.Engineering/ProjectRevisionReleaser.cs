using MES.Application.Abstractions;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Engineering;

/// <summary>
/// Releases a submitted BOM or routing revision on behalf of the product project generator. A product project
/// builds a complete sample product in one step, so the second person who normally approves is replaced by the
/// named generator. Only users who may approve engineering data can use it, and the approval is written to the audit
/// trail with the generator as the approver and the real user in the text.
/// </summary>
public interface IProjectRevisionReleaser
{
    Task ReleaseBomRevisionAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken = default);

    Task ReleaseRoutingRevisionAsync(Guid routingId, Guid revisionId, CancellationToken cancellationToken = default);
}

internal sealed class ProjectRevisionReleaser(
    EngineeringData data,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : IProjectRevisionReleaser
{
    /// <summary>Name that is recorded as approver of revisions released by the generator.</summary>
    public const string GeneratorApproverName = "product-project-generator";

    public async Task ReleaseBomRevisionAsync(Guid bomId, Guid revisionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Approve, cancellationToken);
        var bom = await data.LoadBomAsync(bomId, cancellationToken);
        bom.ReleaseRevision(
            revisionId,
            GeneratorApproverName,
            clock.UtcNow,
            $"Released by the product project generator for {guard.ActorName}");
        audit.Record(
            Domain.Audit.AuditAction.BusinessEvent,
            nameof(Domain.Engineering.Bom),
            bom.Id.ToString(),
            $"{bom.Describe()}: revision {bom.GetRevision(revisionId).RevisionCode} released by the product project generator for {guard.ActorName}");
        await data.Db.SaveChangesAsync(cancellationToken);
    }

    public async Task ReleaseRoutingRevisionAsync(Guid routingId, Guid revisionId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Engineering.Approve, cancellationToken);
        var routing = await data.LoadRoutingAsync(routingId, cancellationToken);
        routing.ReleaseRevision(
            revisionId,
            GeneratorApproverName,
            clock.UtcNow,
            $"Released by the product project generator for {guard.ActorName}");
        audit.Record(
            Domain.Audit.AuditAction.BusinessEvent,
            nameof(Domain.Engineering.Routing),
            routing.Id.ToString(),
            $"Routing {routing.Code}: revision {routing.GetRevision(revisionId).RevisionCode} released by the product project generator for {guard.ActorName}");
        await data.Db.SaveChangesAsync(cancellationToken);
    }
}
