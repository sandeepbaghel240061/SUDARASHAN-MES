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
        var g = api.MapGroup("/organization").WithTags("Organization");

        g.MapGet("/tree", (IOrganizationService s, bool? includeInactive, CancellationToken ct) => s.GetTreeAsync(includeInactive ?? true, ct))
            .WithSummary("Full organization hierarchy from company down to machines and storage locations.");

        // One set of routes serves every level: /organization/{level} where level is e.g. plants, production-lines, machines.
        g.MapGet("/{level}", (string level, Guid? parentId, [AsParameters] PageQuery page, IOrganizationService s, CancellationToken ct)
            => s.ListAsync(Parse(level), parentId, page.ToRequest(), ct))
            .WithSummary("List units of one level: companies, business-units, plants, factories, departments, production-areas, production-lines, work-centers, workstations, machines, warehouses, storage-locations.");
        g.MapGet("/{level}/{id:guid}", (string level, Guid id, IOrganizationService s, CancellationToken ct) => s.GetAsync(Parse(level), id, ct));
        g.MapPost("/{level}", async (string level, OrganizationUnitRequest r, IOrganizationService s, CancellationToken ct) =>
        {
            var created = await s.CreateAsync(r with { Level = Parse(level) }, ct);
            return TypedResults.Created($"/api/v1/organization/{level}/{created.Id}", created);
        });
        g.MapPut("/{level}/{id:guid}", (string level, Guid id, OrganizationUnitRequest r, IOrganizationService s, CancellationToken ct)
            => s.UpdateAsync(Parse(level), id, r with { Level = Parse(level) }, ct));
        g.MapPost("/{level}/{id:guid}/activate", (string level, Guid id, IOrganizationService s, CancellationToken ct) => s.SetActiveAsync(Parse(level), id, true, ct));
        g.MapPost("/{level}/{id:guid}/deactivate", (string level, Guid id, IOrganizationService s, CancellationToken ct) => s.SetActiveAsync(Parse(level), id, false, ct));
        g.MapDelete("/{level}/{id:guid}", async (string level, Guid id, IOrganizationService s, CancellationToken ct) =>
        {
            await s.DeleteAsync(Parse(level), id, ct);
            return TypedResults.NoContent();
        });
        return api;
    }

    private static OrganizationLevel Parse(string level)
        => OrganizationLevels.TryParseRoute(level, out var l) ? l : throw new BadHttpRequestException($"Unknown organization level '{level}'.");

    public static RouteGroupBuilder MapConfigurationEndpoints(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/configuration").WithTags("Configuration");

        g.MapGet("/parameters", (ConfigurationScope? scope, Guid? scopeId, [AsParameters] PageQuery page, IConfigurationService s, CancellationToken ct)
            => s.ListParametersAsync(scope, scopeId, page.ToRequest(), ct));
        g.MapPost("/parameters", (ParameterRequest r, IConfigurationService s, CancellationToken ct) => s.CreateParameterAsync(r, ct));
        g.MapPut("/parameters/{id:guid}", (Guid id, ParameterRequest r, IConfigurationService s, CancellationToken ct) => s.UpdateParameterAsync(id, r, ct));
        g.MapDelete("/parameters/{id:guid}", async (Guid id, IConfigurationService s, CancellationToken ct) => { await s.DeleteParameterAsync(id, ct); return TypedResults.NoContent(); });
        g.MapGet("/parameters/resolve", async (string key, ConfigurationScope scope, Guid? scopeId, IConfigurationService s, CancellationToken ct) =>
                await s.ResolveAsync(key, scope, scopeId, ct) is { } value ? Results.Ok(value) : Results.NotFound())
            .WithSummary("Resolve a parameter for a scope, falling back machine → work center → line → factory → plant → global.");

        g.MapGet("/shifts", (Guid plantId, IConfigurationService s, CancellationToken ct) => s.ListShiftsAsync(plantId, ct));
        g.MapPost("/shifts", (ShiftRequest r, IConfigurationService s, CancellationToken ct) => s.CreateShiftAsync(r, ct));
        g.MapPut("/shifts/{id:guid}", (Guid id, ShiftRequest r, IConfigurationService s, CancellationToken ct) => s.UpdateShiftAsync(id, r, ct));
        g.MapPost("/shifts/{id:guid}/activate", (Guid id, IConfigurationService s, CancellationToken ct) => s.SetShiftActiveAsync(id, true, ct));
        g.MapPost("/shifts/{id:guid}/deactivate", (Guid id, IConfigurationService s, CancellationToken ct) => s.SetShiftActiveAsync(id, false, ct));
        g.MapGet("/shifts/current", (Guid plantId, DateTimeOffset? at, IConfigurationService s, CancellationToken ct) => s.GetCurrentShiftAsync(plantId, at, ct))
            .WithSummary("Which shift (and production date) is running at a plant now, or at a given instant, honouring the plant calendar.");

        g.MapGet("/calendars", (Guid plantId, IConfigurationService s, CancellationToken ct) => s.ListCalendarsAsync(plantId, ct));
        g.MapPost("/calendars", (CalendarRequest r, IConfigurationService s, CancellationToken ct) => s.CreateCalendarAsync(r, ct));
        g.MapPut("/calendars/{id:guid}", (Guid id, CalendarRequest r, IConfigurationService s, CancellationToken ct) => s.UpdateCalendarAsync(id, r, ct));
        g.MapPost("/calendars/{id:guid}/exceptions", (Guid id, CalendarExceptionDto e, IConfigurationService s, CancellationToken ct) => s.AddCalendarExceptionAsync(id, e, ct));
        g.MapDelete("/calendars/{id:guid}/exceptions/{date}", (Guid id, DateOnly date, IConfigurationService s, CancellationToken ct) => s.RemoveCalendarExceptionAsync(id, date, ct));
        return api;
    }

    public static RouteGroupBuilder MapSecurityEndpoints(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users");
        users.MapGet("/", ([AsParameters] PageQuery page, IUserAdministrationService s, CancellationToken ct) => s.ListAsync(page.ToRequest(), ct));
        users.MapGet("/{id:guid}", (Guid id, IUserAdministrationService s, CancellationToken ct) => s.GetAsync(id, ct));
        users.MapPost("/", (CreateUserRequest r, IUserAdministrationService s, CancellationToken ct) => s.CreateAsync(r, ct));
        users.MapPut("/{id:guid}", (Guid id, UpdateUserRequest r, IUserAdministrationService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        users.MapPost("/{id:guid}/activate", (Guid id, IUserAdministrationService s, CancellationToken ct) => s.SetActiveAsync(id, true, ct));
        users.MapPost("/{id:guid}/deactivate", (Guid id, IUserAdministrationService s, CancellationToken ct) => s.SetActiveAsync(id, false, ct));
        users.MapPost("/{id:guid}/unlock", (Guid id, IUserAdministrationService s, CancellationToken ct) => s.UnlockAsync(id, ct));
        users.MapPost("/{id:guid}/reset-password", async (Guid id, ResetPasswordRequest r, IUserAdministrationService s, CancellationToken ct) => { await s.ResetPasswordAsync(id, r, ct); return TypedResults.NoContent(); });
        users.MapPost("/{id:guid}/reset-mfa", async (Guid id, IUserAdministrationService s, CancellationToken ct) => { await s.ResetMfaAsync(id, ct); return TypedResults.NoContent(); });
        users.MapPut("/{id:guid}/roles", (Guid id, SetRolesRequest r, IUserAdministrationService s, CancellationToken ct) => s.SetRolesAsync(id, r, ct));
        users.MapGet("/login-history", (Guid? userId, [AsParameters] PageQuery page, IUserAdministrationService s, CancellationToken ct) => s.GetLoginHistoryAsync(userId, page.ToRequest(), ct));
        users.MapGet("/sessions", (Guid? userId, bool? activeOnly, [AsParameters] PageQuery page, IUserAdministrationService s, CancellationToken ct) => s.GetSessionsAsync(userId, activeOnly ?? true, page.ToRequest(), ct));
        users.MapPost("/sessions/{sessionId:guid}/revoke", async (Guid sessionId, ReasonRequest r, IUserAdministrationService s, CancellationToken ct) => { await s.RevokeSessionAsync(sessionId, r.Reason ?? "", ct); return TypedResults.NoContent(); });

        var roles = api.MapGroup("/roles").WithTags("Roles and permissions");
        roles.MapGet("/", (IRoleService s, CancellationToken ct) => s.ListAsync(ct));
        roles.MapPost("/", (RoleRequest r, IRoleService s, CancellationToken ct) => s.CreateAsync(r, ct));
        roles.MapPut("/{id:guid}", (Guid id, RoleRequest r, IRoleService s, CancellationToken ct) => s.UpdateAsync(id, r, ct));
        roles.MapPut("/{id:guid}/permissions", (Guid id, SetPermissionsRequest r, IRoleService s, CancellationToken ct) => s.SetPermissionsAsync(id, r, ct));
        roles.MapDelete("/{id:guid}", async (Guid id, IRoleService s, CancellationToken ct) => { await s.DeleteAsync(id, ct); return TypedResults.NoContent(); });
        api.MapGet("/permissions", () => Permissions.All).WithTags("Roles and permissions").WithSummary("Catalog of every permission that can be granted to a role.");

        var audit = api.MapGroup("/audit").WithTags("Audit trail");
        audit.MapGet("/", (string? entityType, string? entityId, string? userName, AuditAction? action, DateTimeOffset? from, DateTimeOffset? to,
                [AsParameters] PageQuery page, IAuditQueryService s, CancellationToken ct)
            => s.SearchAsync(new AuditQuery(entityType, entityId, userName, action, from, to), page.ToRequest(), ct));
        audit.MapGet("/entity-types", (IAuditQueryService s, CancellationToken ct) => s.GetEntityTypesAsync(ct));

        var system = api.MapGroup("/system").WithTags("System");
        system.MapGet("/modules", (ISystemService s, CancellationToken ct) => s.GetModulesAsync(ct))
            .WithSummary("Implementation status of every module. Planned modules are placeholders only.");
        system.MapGet("/dashboard", (ISystemService s, CancellationToken ct) => s.GetDashboardAsync(ct));
        return api;
    }
}
