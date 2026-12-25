using MES.Application.Audit;
using MES.Application.Configuration;
using MES.Application.Organization;
using MES.Application.Security;
using MES.Application.SystemInfo;
using MES.Domain.Audit;
using MES.Domain.Configuration;
using MES.Domain.Organization;
using MES.Shared.Security;

namespace MES.API.Endpoints;

internal static class AdministrationEndpoints
{
    public static RouteGroupBuilder MapOrganizationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/organization").WithTags("Organization");

        // Role-based visibility of the organization: which units each role or user can see.
        var workingContext = api.MapGroup("/working-context").WithTags("Organization access");
        workingContext.MapGet(
            "/",
            (IWorkingContextService contextService, CancellationToken cancellationToken)
                => contextService.GetAsync(cancellationToken))
            .WithSummary("The company, plant and factory the signed-in user picked, and what they may pick from.");
        workingContext.MapPut(
            "/",
            (SetWorkingContextRequest request, IWorkingContextService contextService, CancellationToken cancellationToken)
                => contextService.SetAsync(request, cancellationToken))
            .WithSummary("Pick the company, plant and factory. Every screen then shows and saves data only for them.");
        var access = api.MapGroup("/organization-access").WithTags("Organization access");
        access.MapGet(
            "/mine",
            (IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.GetMineAsync(cancellationToken))
            .WithSummary("Whether the signed-in user sees only part of the organization, and which units they were given.");
        access.MapGet(
            "/units",
            (IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.ListAllUnitsAsync(cancellationToken))
            .WithSummary("Every organization unit, to choose from when giving access.");
        access.MapGet(
            "/roles/{roleId:guid}",
            (Guid roleId, IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.ListAsync(OrganizationAccessSubjectKind.Role, roleId, cancellationToken));
        access.MapPut(
            "/roles/{roleId:guid}",
            (Guid roleId, SetOrganizationAccessRequest request, IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.SetAsync(OrganizationAccessSubjectKind.Role, roleId, request, cancellationToken))
            .WithSummary("Replace the organization units a role can see. An empty list removes the restriction.");
        access.MapGet(
            "/users/{userId:guid}",
            (Guid userId, IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.ListAsync(OrganizationAccessSubjectKind.User, userId, cancellationToken));
        access.MapPut(
            "/users/{userId:guid}",
            (Guid userId, SetOrganizationAccessRequest request, IOrganizationAccessService accessService, CancellationToken cancellationToken)
                => accessService.SetAsync(OrganizationAccessSubjectKind.User, userId, request, cancellationToken))
            .WithSummary("Replace the organization units one user can see, in addition to their roles.");

        group
            .MapGet(
                "/tree",
                (
                    IOrganizationService organizationService,
                    bool? includeInactive,
                    CancellationToken cancellationToken) => organizationService.GetTreeAsync(
                        includeInactive ?? true,
                        cancellationToken))
            .WithSummary("Full organization hierarchy from company down to machines and storage locations.");

        // One set of routes serves every level: /organization/{level} where level is e.g. plants, production-lines, machines.
        group
            .MapGet(
                "/{level}",
                (
                    string level,
                    Guid? parentId,
                    [AsParameters] PageQuery page,
                    IOrganizationService organizationService,
                    CancellationToken cancellationToken)
            => organizationService.ListAsync(Parse(level), parentId, page.ToRequest(), cancellationToken))
            .WithSummary(
                "List units of one level: companies, business-units, plants, factories, departments, production-areas, production-lines, work-centers, workstations, machines, warehouses, storage-locations.");
        group.MapGet(
            "/{level}/{id:guid}",
            (
                string level,
                Guid id,
                IOrganizationService organizationService,
                CancellationToken cancellationToken) => organizationService.GetAsync(
                    Parse(level),
                    id,
                    cancellationToken));
        group.MapPost(
            "/{level}",
            async (
                string level,
                OrganizationUnitRequest organizationUnitRequest,
                IOrganizationService organizationService,
                CancellationToken cancellationToken) =>
        {
            var created = await organizationService.CreateAsync(
                organizationUnitRequest with { Level = Parse(level) },
                cancellationToken);
            return TypedResults.Created($"/api/v1/organization/{level}/{created.Id}", created);
        });
        group.MapPut(
            "/{level}/{id:guid}",
            (
                string level,
                Guid id,
                OrganizationUnitRequest organizationUnitRequest,
                IOrganizationService organizationService,
                CancellationToken cancellationToken)
            => organizationService.UpdateAsync(
                Parse(level),
                id,
                organizationUnitRequest with { Level = Parse(level) },
                cancellationToken));
        group.MapPost(
            "/{level}/{id:guid}/activate",
            (
                string level,
                Guid id,
                IOrganizationService organizationService,
                CancellationToken cancellationToken) => organizationService.SetActiveAsync(
                    Parse(level),
                    id,
                    true,
                    cancellationToken));
        group.MapPost(
            "/{level}/{id:guid}/deactivate",
            (
                string level,
                Guid id,
                IOrganizationService organizationService,
                CancellationToken cancellationToken) => organizationService.SetActiveAsync(
                    Parse(level),
                    id,
                    false,
                    cancellationToken));
        group.MapDelete(
            "/{level}/{id:guid}",
            async (
                string level,
                Guid id,
                IOrganizationService organizationService,
                CancellationToken cancellationToken) =>
        {
            await organizationService.DeleteAsync(Parse(level), id, cancellationToken);
            return TypedResults.NoContent();
        });
        return api;
    }

    private static OrganizationLevel Parse(string level)
    {
        return OrganizationLevels.TryParseRoute(level, out var organizationLevel)
            ? organizationLevel
            : throw new BadHttpRequestException($"Unknown organization level '{level}'.");
    }

    public static RouteGroupBuilder MapConfigurationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/configuration").WithTags("Configuration");

        group.MapGet(
            "/parameters",
            (
                ConfigurationScope? scope,
                Guid? scopeId,
                [AsParameters] PageQuery page,
                IConfigurationService configurationService,
                CancellationToken cancellationToken)
            => configurationService.ListParametersAsync(scope, scopeId, page.ToRequest(), cancellationToken));
        group.MapPost(
            "/parameters",
            (
                ParameterRequest parameterRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.CreateParameterAsync(
                    parameterRequest,
                    cancellationToken));
        group.MapPut(
            "/parameters/{id:guid}",
            (
                Guid id,
                ParameterRequest parameterRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateParameterAsync(
                    id,
                    parameterRequest,
                    cancellationToken));
        group.MapDelete(
            "/parameters/{id:guid}",
            async (Guid id, IConfigurationService configurationService, CancellationToken cancellationToken) => {
            await configurationService.DeleteParameterAsync(id, cancellationToken);
            return TypedResults.NoContent();
        });
        group
            .MapGet(
                "/parameters/resolve",
                async (
                    string key,
                    ConfigurationScope scope,
                    Guid? scopeId,
                    IConfigurationService configurationService,
                    CancellationToken cancellationToken) =>
                await configurationService.ResolveAsync(key, scope, scopeId, cancellationToken) is { } value
                    ? Results.Ok(value)
                    : Results.NotFound())
            .WithSummary(
                "Resolve a parameter for a scope, falling back machine → work center → line → factory → plant → global.");

        group.MapGet(
            "/shifts",
            (
                Guid plantId,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.ListShiftsAsync(
                    plantId,
                    cancellationToken));
        group.MapPost(
            "/shifts",
            (
                ShiftRequest shiftRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.CreateShiftAsync(
                    shiftRequest,
                    cancellationToken));
        group.MapPut(
            "/shifts/{id:guid}",
            (
                Guid id,
                ShiftRequest shiftRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateShiftAsync(
                    id,
                    shiftRequest,
                    cancellationToken));
        group.MapPost(
            "/shifts/{id:guid}/activate",
            (
                Guid id,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.SetShiftActiveAsync(
                    id,
                    true,
                    cancellationToken));
        group.MapPost(
            "/shifts/{id:guid}/deactivate",
            (
                Guid id,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.SetShiftActiveAsync(
                    id,
                    false,
                    cancellationToken));
        group
            .MapGet(
                "/shifts/current",
                (
                    Guid plantId,
                    DateTimeOffset? at,
                    IConfigurationService configurationService,
                    CancellationToken cancellationToken) => configurationService.GetCurrentShiftAsync(
                        plantId,
                        at,
                        cancellationToken))
            .WithSummary(
                "Which shift (and production date) is running at a plant now, or at a given instant, honouring the plant calendar.");

        group.MapGet(
            "/calendars",
            (
                Guid plantId,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.ListCalendarsAsync(
                    plantId,
                    cancellationToken));
        group.MapPost(
            "/calendars",
            (
                CalendarRequest calendarRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.CreateCalendarAsync(
                    calendarRequest,
                    cancellationToken));
        group.MapPut(
            "/calendars/{id:guid}",
            (
                Guid id,
                CalendarRequest calendarRequest,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.UpdateCalendarAsync(
                    id,
                    calendarRequest,
                    cancellationToken));
        group.MapPost(
            "/calendars/{id:guid}/exceptions",
            (
                Guid id,
                CalendarExceptionDto calendarExceptionDto,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.AddCalendarExceptionAsync(
                    id,
                    calendarExceptionDto,
                    cancellationToken));
        group.MapDelete(
            "/calendars/{id:guid}/exceptions/{date}",
            (
                Guid id,
                DateOnly date,
                IConfigurationService configurationService,
                CancellationToken cancellationToken) => configurationService.RemoveCalendarExceptionAsync(
                    id,
                    date,
                    cancellationToken));
        return api;
    }

    public static RouteGroupBuilder MapSecurityEndpoints(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users");
        users.MapGet(
            "/",
            (
                [AsParameters] PageQuery page,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.ListAsync(
                    page.ToRequest(),
                    cancellationToken));
        users.MapGet(
            "/{id:guid}",
            (
                Guid id,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.GetAsync(id, cancellationToken));
        users.MapPost(
            "/",
            (
                CreateUserRequest createUserRequest,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.CreateAsync(
                    createUserRequest,
                    cancellationToken));
        users.MapPut(
            "/{id:guid}",
            (
                Guid id,
                UpdateUserRequest updateUserRequest,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.UpdateAsync(
                    id,
                    updateUserRequest,
                    cancellationToken));
        users.MapPost(
            "/{id:guid}/activate",
            (
                Guid id,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.SetActiveAsync(
                    id,
                    true,
                    cancellationToken));
        users.MapPost(
            "/{id:guid}/deactivate",
            (
                Guid id,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.SetActiveAsync(
                    id,
                    false,
                    cancellationToken));
        users.MapPost(
            "/{id:guid}/unlock",
            (
                Guid id,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.UnlockAsync(id, cancellationToken));
        users.MapPost(
            "/{id:guid}/reset-password",
            async (
                Guid id,
                ResetPasswordRequest resetPasswordRequest,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => {
            await userAdministrationService.ResetPasswordAsync(id, resetPasswordRequest, cancellationToken);
            return TypedResults.NoContent();
        });
        users.MapPost(
            "/{id:guid}/reset-mfa",
            async (
                Guid id,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => {
            await userAdministrationService.ResetMfaAsync(id, cancellationToken);
            return TypedResults.NoContent();
        });
        users.MapPut(
            "/{id:guid}/roles",
            (
                Guid id,
                SetRolesRequest setRolesRequest,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.SetRolesAsync(
                    id,
                    setRolesRequest,
                    cancellationToken));
        users.MapGet(
            "/login-history",
            (
                Guid? userId,
                [AsParameters] PageQuery page,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.GetLoginHistoryAsync(
                    userId,
                    page.ToRequest(),
                    cancellationToken));
        users.MapGet(
            "/sessions",
            (
                Guid? userId,
                bool? activeOnly,
                [AsParameters] PageQuery page,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => userAdministrationService.GetSessionsAsync(
                    userId,
                    activeOnly ?? true,
                    page.ToRequest(),
                    cancellationToken));
        users.MapPost(
            "/sessions/{sessionId:guid}/revoke",
            async (
                Guid sessionId,
                ReasonRequest reasonRequest,
                IUserAdministrationService userAdministrationService,
                CancellationToken cancellationToken) => {
            await userAdministrationService.RevokeSessionAsync(
                sessionId,
                reasonRequest.Reason ?? "",
                cancellationToken);
            return TypedResults.NoContent();
        });

        var roles = api.MapGroup("/roles").WithTags("Roles and permissions");
        roles.MapGet(
            "/",
            (
                IRoleService roleService,
                CancellationToken cancellationToken) => roleService.ListAsync(cancellationToken));
        roles.MapPost(
            "/",
            (
                RoleRequest roleRequest,
                IRoleService roleService,
                CancellationToken cancellationToken) => roleService.CreateAsync(roleRequest, cancellationToken));
        roles.MapPut(
            "/{id:guid}",
            (
                Guid id,
                RoleRequest roleRequest,
                IRoleService roleService,
                CancellationToken cancellationToken) => roleService.UpdateAsync(id, roleRequest, cancellationToken));
        roles.MapPut(
            "/{id:guid}/permissions",
            (
                Guid id,
                SetPermissionsRequest setPermissionsRequest,
                IRoleService roleService,
                CancellationToken cancellationToken) => roleService.SetPermissionsAsync(
                    id,
                    setPermissionsRequest,
                    cancellationToken));
        roles.MapDelete(
            "/{id:guid}",
            async (Guid id, IRoleService roleService, CancellationToken cancellationToken) => {
            await roleService.DeleteAsync(id, cancellationToken);
            return TypedResults.NoContent();
        });
        api
            .MapGet("/permissions", () => Permissions.All)
            .WithTags("Roles and permissions")
            .WithSummary("Catalog of every permission that can be granted to a role.");

        var audit = api.MapGroup("/audit").WithTags("Audit trail");
        audit.MapGet(
            "/",
            (
                string? entityType,
                string? entityId,
                string? userName,
                AuditAction? action,
                DateTimeOffset? from,
                DateTimeOffset? to,
                [AsParameters] PageQuery page,
                IAuditQueryService auditQueryService,
                CancellationToken cancellationToken)
            => auditQueryService.SearchAsync(
                new AuditQuery(entityType, entityId, userName, action, from, to),
                page.ToRequest(),
                cancellationToken));
        audit.MapGet(
            "/entity-types",
            (
                IAuditQueryService auditQueryService,
                CancellationToken cancellationToken) => auditQueryService.GetEntityTypesAsync(cancellationToken));

        var system = api.MapGroup("/system").WithTags("System");
        system
            .MapGet(
                "/modules",
                (
                    ISystemService systemService,
                    CancellationToken cancellationToken) => systemService.GetModulesAsync(cancellationToken))
            .WithSummary("Implementation status of every module. Planned modules are placeholders only.");
        system.MapGet(
            "/dashboard",
            (
                ISystemService systemService,
                CancellationToken cancellationToken) => systemService.GetDashboardAsync(cancellationToken));
        return api;
    }
}
