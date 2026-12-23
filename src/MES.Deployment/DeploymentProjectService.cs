using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Deployment.Items;
using MES.Domain.Deployment;
using MES.Shared.Security;
using Microsoft.EntityFrameworkCore;

namespace MES.Deployment;

public interface IDeploymentProjectService
{
    Task<IReadOnlyList<ProjectSummaryDto>> ListAsync(string? search, CancellationToken cancellationToken = default);
    Task<ProjectDto> GetAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<ProjectDto> CreateAsync(ProjectRequest request, CancellationToken cancellationToken = default);
    Task<ProjectDto> UpdateAsync(Guid projectId, ProjectRequest request, CancellationToken cancellationToken = default);

    /// <summary>The items that can be added to a project (released processes, business rules), for the item picker.</summary>
    Task<IReadOnlyList<ItemSummaryDto>> SearchItemsAsync(DeploymentItemKind? kind, string? search, CancellationToken cancellationToken = default);

    /// <summary>Adds an item and, automatically, the items it needs (for example the process a rule starts).</summary>
    Task<ProjectDto> AddItemAsync(Guid projectId, AddProjectItemRequest request, CancellationToken cancellationToken = default);
    Task<ProjectDto> RemoveItemAsync(Guid projectId, Guid itemId, CancellationToken cancellationToken = default);
    Task<ProjectDto> SetItemIgnoredAsync(Guid projectId, Guid itemId, bool isIgnored, CancellationToken cancellationToken = default);
    Task<ProjectDto> AddRequiredProjectAsync(Guid projectId, RequiredProjectRequest request, CancellationToken cancellationToken = default);
    Task<ProjectDto> RemoveRequiredProjectAsync(Guid projectId, string requiredProjectCode, CancellationToken cancellationToken = default);

    /// <summary>Compares every item with what was last put into a package: new, changed, unchanged, missing.</summary>
    Task<IReadOnlyList<DetectedChangeDto>> DetectChangesAsync(Guid projectId, CancellationToken cancellationToken = default);
}

/// <summary>Projects: the lists of items that are transported together.</summary>
internal sealed class DeploymentProjectService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    ItemHandlers handlers,
    DeploymentSite site) : IDeploymentProjectService
{
    private const int MaximumAutomaticDependencies = 200;

    public async Task<IReadOnlyList<ProjectSummaryDto>> ListAsync(string? search, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var query = db.DeploymentProjects.AsNoTracking().Include(project => project.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = QueryExtensions.LikePattern(search);
            query = query.Where(project => EF.Functions.Like(EF.Property<string>(project, "Code").ToUpper(), pattern, "\\")
                || EF.Functions.Like(project.Name.ToUpper(), pattern, "\\")
                || (project.FolderPath != null && EF.Functions.Like(project.FolderPath.ToUpper(), pattern, "\\")));
        }
        var projects = await query.OrderBy(project => project.FolderPath).ThenBy(project => EF.Property<string>(project, "Code")).ToListAsync(cancellationToken);
        return projects
            .Select(project => new ProjectSummaryDto(
                project.Id,
                project.Code,
                project.Name,
                project.FolderPath,
                project.OwnerSiteCode,
                project.IsImported,
                project.Items.Count(item => !item.IsAutomaticDependency || item.Status == ProjectItemStatus.Active),
                project.LastBuildNumber))
            .ToList();
    }

    public async Task<ProjectDto> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var project = await LoadAsync(projectId, tracking: false, cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> CreateAsync(ProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var siteCode = await site.SiteCodeAsync(cancellationToken);
        var project = new DeploymentProject(request.Code, request.Name, request.Description, request.FolderPath, siteCode, isImported: false);
        if (await db.DeploymentProjects.AnyAsync(existing => existing.Code == project.Code, cancellationToken))
        {
            throw new ConflictException($"A project with code {project.Code} already exists.");
        }
        db.DeploymentProjects.Add(project);
        audit.Record(AuditAction.Created, nameof(DeploymentProject), project.Id.ToString(), $"Created deployment project {project.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> UpdateAsync(Guid projectId, ProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        project.Update(request.Name, request.Description, request.FolderPath);
        audit.Record(AuditAction.Updated, nameof(DeploymentProject), project.Id.ToString(), $"Changed deployment project {project.Code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<IReadOnlyList<ItemSummaryDto>> SearchItemsAsync(
        DeploymentItemKind? kind,
        string? search,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var selectedHandlers = kind is { } selectedKind ? [handlers.For(selectedKind)] : handlers.All.ToList();
        var found = new List<ItemSummaryDto>();
        foreach (var handler in selectedHandlers)
        {
            found.AddRange(await handler.SearchAsync(search, 50, cancellationToken));
        }
        return found.OrderBy(item => item.Kind).ThenBy(item => item.Code).ToList();
    }

    public async Task<ProjectDto> AddItemAsync(Guid projectId, AddProjectItemRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        var code = Guard.Code(request.Code, "Item code");
        var handler = handlers.For(request.Kind);
        var itemName = await handler.FindNameAsync(code, cancellationToken)
            ?? throw new DomainException($"There is no {request.Kind} with code {code} on this system.");
        project.AddItem(request.Kind, code, itemName, isAutomaticDependency: false);
        await AddAutomaticDependenciesAsync(project, new ItemReference(request.Kind, code), cancellationToken);
        audit.Record(AuditAction.Updated, nameof(DeploymentProject), project.Id.ToString(), $"Project {project.Code}: added {request.Kind} {code}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> RemoveItemAsync(Guid projectId, Guid itemId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        project.RemoveItem(itemId);
        audit.Record(AuditAction.Updated, nameof(DeploymentProject), project.Id.ToString(), $"Project {project.Code}: removed an item");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> SetItemIgnoredAsync(Guid projectId, Guid itemId, bool isIgnored, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        project.SetItemIgnored(itemId, isIgnored);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> AddRequiredProjectAsync(Guid projectId, RequiredProjectRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        var requiredCode = Guard.Code(request.ProjectCode, "Required project");
        var requiredProject = await db.DeploymentProjects.AsNoTracking()
            .Include(candidate => candidate.Requirements)
            .FirstOrDefaultAsync(candidate => candidate.Code == requiredCode, cancellationToken)
            ?? throw new DomainException($"There is no project with code {requiredCode}.");
        if (await RequiresAsync(requiredProject.Code, project.Code, cancellationToken))
        {
            throw new DomainException($"Project {requiredCode} already requires {project.Code}; a circular requirement is not allowed.");
        }
        project.AddRequirement(requiredCode);
        audit.Record(AuditAction.Updated, nameof(DeploymentProject), project.Id.ToString(), $"Project {project.Code} now requires {requiredCode}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<ProjectDto> RemoveRequiredProjectAsync(Guid projectId, string requiredProjectCode, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Design, cancellationToken);
        var project = await LoadAsync(projectId, tracking: true, cancellationToken);
        project.RemoveRequirement(requiredProjectCode);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(project);
    }

    public async Task<IReadOnlyList<DetectedChangeDto>> DetectChangesAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var project = await LoadAsync(projectId, tracking: false, cancellationToken);
        return await DetectChangesOfAsync(project, handlers, cancellationToken);
    }

    internal static async Task<IReadOnlyList<DetectedChangeDto>> DetectChangesOfAsync(
        DeploymentProject project,
        ItemHandlers handlers,
        CancellationToken cancellationToken)
    {
        var changes = new List<DetectedChangeDto>();
        foreach (var item in project.Items.OrderBy(item => item.Kind).ThenBy(item => item.ItemCode))
        {
            if (item.Status == ProjectItemStatus.Ignored)
            {
                changes.Add(new DetectedChangeDto(item.Id, item.Kind, item.ItemCode, item.ItemName, ItemChange.Ignored, null));
                continue;
            }
            var currentHash = await handlers.For(item.Kind).CurrentHashAsync(item.ItemCode, cancellationToken);
            if (currentHash is null)
            {
                changes.Add(new DetectedChangeDto(item.Id, item.Kind, item.ItemCode, item.ItemName, ItemChange.Missing, "Not found here, or no released version."));
            }
            else if (item.LastPackagedHash is null)
            {
                changes.Add(new DetectedChangeDto(item.Id, item.Kind, item.ItemCode, item.ItemName, ItemChange.New, "Not in any package yet."));
            }
            else if (item.LastPackagedHash != currentHash)
            {
                changes.Add(new DetectedChangeDto(item.Id, item.Kind, item.ItemCode, item.ItemName, ItemChange.Changed, $"Changed since build {item.LastPackagedBuild}."));
            }
            else
            {
                changes.Add(new DetectedChangeDto(item.Id, item.Kind, item.ItemCode, item.ItemName, ItemChange.Unchanged, null));
            }
        }
        return changes;
    }

    private async Task AddAutomaticDependenciesAsync(DeploymentProject project, ItemReference start, CancellationToken cancellationToken)
    {
        var visited = new HashSet<(DeploymentItemKind, string)> { (start.Kind, start.Code) };
        var queue = new Queue<ItemReference>();
        queue.Enqueue(start);
        while (queue.Count > 0 && visited.Count <= MaximumAutomaticDependencies)
        {
            var current = queue.Dequeue();
            var references = await handlers.For(current.Kind).ReferencesAsync(current.Code, cancellationToken);
            foreach (var reference in references)
            {
                if (!visited.Add((reference.Kind, reference.Code)))
                {
                    continue;
                }
                var referencedName = await handlers.For(reference.Kind).FindNameAsync(reference.Code, cancellationToken);
                if (referencedName is null)
                {
                    continue;
                }
                project.AddItem(reference.Kind, reference.Code, referencedName, isAutomaticDependency: true);
                queue.Enqueue(reference);
            }
        }
    }

    /// <summary>True when project <paramref name="projectCode"/> requires <paramref name="otherProjectCode"/>, directly or through other projects.</summary>
    private async Task<bool> RequiresAsync(string projectCode, string otherProjectCode, CancellationToken cancellationToken)
    {
        var allRequirements = await db.DeploymentProjects.AsNoTracking()
            .Include(project => project.Requirements)
            .ToListAsync(cancellationToken);
        var requirementsByProject = allRequirements.ToDictionary(
            project => project.Code,
            project => project.Requirements.Select(requirement => requirement.RequiredProjectCode).ToList());
        var visited = new HashSet<string>();
        var pending = new Stack<string>();
        pending.Push(projectCode);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
            {
                continue;
            }
            if (current == otherProjectCode)
            {
                return true;
            }
            if (requirementsByProject.TryGetValue(current, out var required))
            {
                foreach (var requiredCode in required)
                {
                    pending.Push(requiredCode);
                }
            }
        }
        return false;
    }

    internal async Task<DeploymentProject> LoadAsync(Guid projectId, bool tracking, CancellationToken cancellationToken)
    {
        var query = tracking ? db.DeploymentProjects.AsQueryable() : db.DeploymentProjects.AsNoTracking();
        return await query
            .Include(project => project.Items)
            .Include(project => project.Requirements)
            .FirstOrDefaultAsync(project => project.Id == projectId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentProject), projectId);
    }

    internal static ProjectDto ToDto(DeploymentProject project)
    {
        var itemDtos = project.Items
            .OrderBy(item => item.Kind)
            .ThenBy(item => item.ItemCode)
            .Select(item => new ProjectItemDto(item.Id, item.Kind, item.ItemCode, item.ItemName, item.Status, item.IsAutomaticDependency, item.LastPackagedBuild))
            .ToList();
        return new ProjectDto(
            project.Id,
            project.Code,
            project.Name,
            project.Description,
            project.FolderPath,
            project.OwnerSiteCode,
            project.IsImported,
            project.LastBuildNumber,
            itemDtos,
            project.Requirements.Select(requirement => requirement.RequiredProjectCode).OrderBy(code => code).ToList());
    }
}
