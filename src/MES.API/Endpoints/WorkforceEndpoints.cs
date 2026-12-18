using MES.Workforce;

namespace MES.API.Endpoints;

internal static class WorkforceEndpoints
{
    public static RouteGroupBuilder MapWorkforceEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/workforce").WithTags("Workforce: skills, qualifications and labor");
        group.MapGet(
            "/skills",
            (bool? includeInactive, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.SkillsAsync(includeInactive ?? false, cancellationToken));
        group
            .MapPost(
                "/skills",
                (SkillRequest request, IWorkforceService workforceService, CancellationToken cancellationToken)
                    => workforceService.CreateSkillAsync(request, cancellationToken))
            .WithSummary("Define a skill. Once active, routing operations that name it require a qualified operator.");
        group.MapPut(
            "/skills/{id:guid}",
            (Guid id, SkillRequest request, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.UpdateSkillAsync(id, request, cancellationToken));
        group.MapPost(
            "/skills/{id:guid}/active",
            (Guid id, ActiveRequest request, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.SetSkillActiveAsync(id, request.Active, cancellationToken));
        group.MapGet(
            "/qualifications",
            (
                Guid? operatorId,
                Guid? skillId,
                bool? activeOnly,
                int? expiringWithinDays,
                IWorkforceService workforceService,
                CancellationToken cancellationToken)
            => workforceService.QualificationsAsync(
                new QualificationFilter(operatorId, skillId, activeOnly ?? false, expiringWithinDays),
                cancellationToken));
        group
            .MapPost(
                "/qualifications",
                (GrantQualificationRequest request, IWorkforceService workforceService, CancellationToken cancellationToken)
                    => workforceService.GrantAsync(request, cancellationToken))
            .WithSummary("Grant or renew an operator qualification (workforce.manage). Nobody can qualify themselves.");
        group.MapPost(
            "/qualifications/{id:guid}/revoke",
            (Guid id, RevokeQualificationRequest request, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.RevokeAsync(id, request, cancellationToken));
        group.MapGet(
            "/skill-matrix",
            (Guid? plantId, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.SkillMatrixAsync(plantId, cancellationToken));
        group
            .MapGet(
                "/labor",
                (
                    DateTimeOffset? fromUtc,
                    DateTimeOffset? toUtc,
                    Guid? plantId,
                    IWorkforceService workforceService,
                    CancellationToken cancellationToken)
                => workforceService.LaborReportAsync(fromUtc, toUtc, plantId, cancellationToken))
            .WithSummary("Production labor per operator from production reports (default: last 7 days).");
        group.MapGet(
            "/check",
            (Guid operatorId, string skillCode, Guid? workCenterId, IWorkforceService workforceService, CancellationToken cancellationToken)
                => workforceService.CheckAsync(operatorId, skillCode, workCenterId, cancellationToken));
        return api;
    }
}
