using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Common;
using MES.Domain.Deployment;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.Deployment;

public interface IDeploymentPackageService
{
    Task<PagedResult<PackageSummaryDto>> ListAsync(PackageFilter filter, PageRequest page, CancellationToken cancellationToken = default);
    Task<PackageDto> GetAsync(Guid packageId, CancellationToken cancellationToken = default);

    /// <summary>Makes a package from a project (everything, latest changes, all changes or a selection).</summary>
    Task<PackageDto> GenerateAsync(GeneratePackageRequest request, CancellationToken cancellationToken = default);

    /// <summary>The package as a file that can be saved and loaded on another system.</summary>
    Task<PackageFile> ExportAsync(Guid packageId, CancellationToken cancellationToken = default);

    /// <summary>Loads a package file into the package repository of this system (does not deploy it).</summary>
    Task<PackageDto> LoadAsync(PackageFile file, CancellationToken cancellationToken = default);

    /// <summary>Takes in a package that another system sent (needs the manage permission).</summary>
    Task<PackageDto> ReceiveAsync(PackageFile file, CancellationToken cancellationToken = default);

    /// <summary>Shows how each item of a package differs from what this system has now.</summary>
    Task<PackageComparisonDto> CompareAsync(Guid packageId, CancellationToken cancellationToken = default);
}

/// <summary>
/// The package repository: generates packages from projects, reads and writes package files and compares a package
/// with what this system has. Packages never change after they are made.
/// </summary>
internal sealed class DeploymentPackageService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    ItemHandlers handlers,
    DeploymentSite site,
    IOptions<DeploymentSettings> settings) : IDeploymentPackageService
{
    public async Task<PagedResult<PackageSummaryDto>> ListAsync(PackageFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var packages = db.DeploymentPackages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.ProjectCode))
        {
            var projectCode = filter.ProjectCode.Trim().ToUpperInvariant();
            packages = packages.Where(package => package.ProjectCode == projectCode);
        }
        if (filter.Origin is { } origin)
        {
            packages = packages.Where(package => package.Origin == origin);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            packages = packages.Where(package => EF.Functions.Like(package.ProjectCode.ToUpper(), pattern, "\\")
                || EF.Functions.Like(package.ProjectName.ToUpper(), pattern, "\\")
                || (package.CaseReference != null && EF.Functions.Like(package.CaseReference.ToUpper(), pattern, "\\")));
        }
        var totalCount = await packages.CountAsync(cancellationToken);
        var pageOfPackages = await packages
            .OrderByDescending(package => package.PackageCreatedAtUtc)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(package => new PackageSummaryDto(
                package.Id,
                package.ProjectCode,
                package.ProjectName,
                package.BuildNumber,
                package.Method,
                package.Origin,
                package.SourceSite,
                package.ItemCount,
                package.SizeBytes,
                package.CaseReference,
                package.PackageCreatedBy,
                package.PackageCreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new PagedResult<PackageSummaryDto>(pageOfPackages, totalCount, page.SafePage, page.SafePageSize);
    }

    public async Task<PackageDto> GetAsync(Guid packageId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var package = await LoadPackageAsync(packageId, cancellationToken);
        var content = PackageContent.FromJson(package.ContentJson);
        var deployedOn = await db.DeploymentActions.AsNoTracking()
            .Where(action => action.DeploymentPackageId == packageId
                && (action.Type == DeploymentActionType.Deploy || action.Type == DeploymentActionType.Redeploy || action.Type == DeploymentActionType.MarkAsDeployed)
                && action.Status == DeploymentActionStatus.Succeeded)
            .Select(action => new DeployedOnDto(action.EnvironmentCode, action.ProcessedAtUtc ?? action.RequestedAtUtc))
            .ToListAsync(cancellationToken);
        return ToDto(package, content, deployedOn);
    }

    public async Task<PackageDto> GenerateAsync(GeneratePackageRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Generate, cancellationToken);
        var project = await db.DeploymentProjects
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.Requirements)
            .FirstOrDefaultAsync(candidate => candidate.Id == request.ProjectId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentProject), request.ProjectId);
        if (project.IsImported)
        {
            throw new DomainException($"Project {project.Code} was imported from site {project.OwnerSiteCode}; packages are generated where it was made.");
        }
        var siteCode = await site.SiteCodeAsync(cancellationToken);
        var changes = await DeploymentProjectService.DetectChangesOfAsync(project, handlers, cancellationToken);
        var missingItems = changes.Where(change => change.Change == ItemChange.Missing).ToList();
        if (missingItems.Count > 0)
        {
            throw new DomainException(
                "A package cannot be generated while items are missing or have no released version: "
                + string.Join(", ", missingItems.Take(5).Select(change => change.Code))
                + ". Release them, remove them from the project or ignore them.");
        }

        var ownPackages = await db.DeploymentPackages.AsNoTracking()
            .Where(package => package.ProjectCode == project.Code && package.SourceSite == siteCode)
            .OrderByDescending(package => package.BuildNumber)
            .ToListAsync(cancellationToken);
        var lastEverythingPackage = ownPackages.FirstOrDefault(package => package.Method == PackageGenerationMethod.Everything);
        if (request.Method is PackageGenerationMethod.LatestChanges or PackageGenerationMethod.AllChanges && lastEverythingPackage is null)
        {
            throw new DomainException("Generate an Everything package first; changes are always counted from a complete package.");
        }

        var selectedChanges = await SelectItemsAsync(request, changes, lastEverythingPackage, cancellationToken);
        if (selectedChanges.Count == 0)
        {
            throw new DomainException("There is nothing to put in a package: no item is new or changed.");
        }

        var packageItems = new List<PackageItem>();
        foreach (var change in selectedChanges)
        {
            var exported = await handlers.For(change.Kind).ExportAsync(change.Code, cancellationToken)
                ?? throw new DomainException($"{change.Kind} {change.Code} no longer exists.");
            packageItems.Add(exported);
        }

        var requirements = await RequirementsOfAsync(project, ownPackages, request.Method, cancellationToken);
        var buildNumber = project.TakeNextBuildNumber();
        var content = new PackageContent(
            PackageContent.CurrentFormat,
            project.Code,
            project.Name,
            project.Description,
            buildNumber,
            request.Method,
            siteCode,
            clock.UtcNow,
            guard.ActorName,
            request.CaseReference,
            request.Note,
            packageItems,
            requirements);
        var contentJson = content.ToJson();
        var package = new DeploymentPackage(
            project.Code,
            project.Name,
            buildNumber,
            request.Method,
            PackageOrigin.Generated,
            siteCode,
            contentJson,
            PackageContent.ChecksumOf(contentJson),
            packageItems.Count,
            request.CaseReference,
            request.Note,
            guard.ActorName,
            content.CreatedAtUtc);
        foreach (var requirement in requirements)
        {
            package.AddDependency(requirement.ProjectCode, requirement.BuildNumber);
        }
        foreach (var packageItem in packageItems)
        {
            var projectItem = project.Items.First(item => item.Kind == packageItem.Kind && item.ItemCode == packageItem.Code);
            projectItem.MarkPackaged(packageItem.ContentHash, buildNumber);
        }
        db.DeploymentPackages.Add(package);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(DeploymentPackage),
            package.Id.ToString(),
            $"Generated package {project.Code} build {buildNumber} ({request.Method}, {packageItems.Count} items)");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(package, content, []);
    }

    public async Task<PackageFile> ExportAsync(Guid packageId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Generate, cancellationToken);
        var package = await LoadPackageAsync(packageId, cancellationToken);
        audit.Record(AuditAction.BusinessEvent, nameof(DeploymentPackage), package.Id.ToString(), $"Downloaded package {package.ProjectCode} build {package.BuildNumber}");
        await db.SaveChangesAsync(cancellationToken);
        return new PackageFile(package.ContentJson, package.Checksum);
    }

    public async Task<PackageDto> LoadAsync(PackageFile file, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Generate, cancellationToken);
        return await TakeInAsync(file, PackageOrigin.Loaded, cancellationToken);
    }

    public async Task<PackageDto> ReceiveAsync(PackageFile file, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Manage, cancellationToken);
        return await TakeInAsync(file, PackageOrigin.Received, cancellationToken);
    }

    public async Task<PackageComparisonDto> CompareAsync(Guid packageId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Deployment.Read, cancellationToken);
        var package = await LoadPackageAsync(packageId, cancellationToken);
        var content = PackageContent.FromJson(package.ContentJson);
        var deployedItems = await db.DeployedItems.AsNoTracking().ToListAsync(cancellationToken);
        var comparisons = new List<ItemComparisonDto>();
        foreach (var packageItem in content.Items.OrderBy(item => item.Kind).ThenBy(item => item.Code))
        {
            var handler = handlers.For(packageItem.Kind);
            var currentHash = await handler.CurrentHashAsync(packageItem.Code, cancellationToken);
            if (currentHash is null)
            {
                comparisons.Add(new ItemComparisonDto(packageItem.Kind, packageItem.Code, packageItem.Name, ItemRelation.NotHere, []));
            }
            else if (currentHash == packageItem.ContentHash)
            {
                comparisons.Add(new ItemComparisonDto(packageItem.Kind, packageItem.Code, packageItem.Name, ItemRelation.Same, []));
            }
            else
            {
                var deployed = deployedItems.FirstOrDefault(item => item.Kind == packageItem.Kind && item.ItemCode == packageItem.Code);
                var relation = deployed is not null && deployed.ContentHash != currentHash ? ItemRelation.LocallyChanged : ItemRelation.Different;
                var differences = await handler.DifferencesAsync(packageItem, cancellationToken);
                comparisons.Add(new ItemComparisonDto(packageItem.Kind, packageItem.Code, packageItem.Name, relation, differences));
            }
        }
        return new PackageComparisonDto(package.Id, package.ProjectCode, package.BuildNumber, comparisons);
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<List<DetectedChangeDto>> SelectItemsAsync(
        GeneratePackageRequest request,
        IReadOnlyList<DetectedChangeDto> changes,
        DeploymentPackage? lastEverythingPackage,
        CancellationToken cancellationToken)
    {
        var activeChanges = changes.Where(change => change.Change != ItemChange.Ignored).ToList();
        switch (request.Method)
        {
            case PackageGenerationMethod.Everything:
                return activeChanges;
            case PackageGenerationMethod.LatestChanges:
                return activeChanges.Where(change => change.Change is ItemChange.New or ItemChange.Changed).ToList();
            case PackageGenerationMethod.AllChanges:
                // Everything that is not in the last complete package, or whose content differs from what is in it.
                var baselineHashes = PackageContent.FromJson(lastEverythingPackage!.ContentJson).Items
                    .ToDictionary(item => (item.Kind, item.Code), item => item.ContentHash);
                var changedSinceBaseline = new List<DetectedChangeDto>();
                foreach (var change in activeChanges)
                {
                    var currentHash = await handlers.For(change.Kind).CurrentHashAsync(change.Code, cancellationToken);
                    var isUnchangedSinceBaseline = baselineHashes.TryGetValue((change.Kind, change.Code), out var baselineHash)
                        && baselineHash == currentHash;
                    if (!isUnchangedSinceBaseline)
                    {
                        changedSinceBaseline.Add(change);
                    }
                }
                return changedSinceBaseline;
            case PackageGenerationMethod.FromSelection:
                var selectedIds = request.SelectedItemIds ?? [];
                if (selectedIds.Count == 0)
                {
                    throw new DomainException("Pick at least one item for a package from a selection.");
                }
                var chosen = activeChanges.Where(change => selectedIds.Contains(change.ItemId)).ToList();
                if (chosen.Count != selectedIds.Count)
                {
                    throw new DomainException("Some of the picked items are not active items of this project.");
                }
                return chosen;
            default:
                throw new DomainException("Unknown way of generating a package.");
        }
    }

    private async Task<IReadOnlyList<PackageRequirement>> RequirementsOfAsync(
        DeploymentProject project,
        IReadOnlyList<DeploymentPackage> ownPackages,
        PackageGenerationMethod method,
        CancellationToken cancellationToken)
    {
        var requirements = new List<PackageRequirement>();
        if (method != PackageGenerationMethod.Everything)
        {
            var previousComplete = ownPackages.FirstOrDefault(package => package.Method != PackageGenerationMethod.FromSelection);
            if (previousComplete is not null)
            {
                requirements.Add(new PackageRequirement(project.Code, previousComplete.BuildNumber));
            }
        }
        foreach (var requirement in project.Requirements)
        {
            var newestPackageOfRequiredProject = await db.DeploymentPackages.AsNoTracking()
                .Where(package => package.ProjectCode == requirement.RequiredProjectCode && package.Method != PackageGenerationMethod.FromSelection)
                .OrderByDescending(package => package.BuildNumber)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new DomainException($"Project {project.Code} requires project {requirement.RequiredProjectCode}, which has no package yet. Generate that package first.");
            requirements.Add(new PackageRequirement(newestPackageOfRequiredProject.ProjectCode, newestPackageOfRequiredProject.BuildNumber));
        }
        return requirements;
    }

    private async Task<PackageDto> TakeInAsync(PackageFile file, PackageOrigin origin, CancellationToken cancellationToken)
    {
        var maximumBytes = settings.Value.MaximumPackageMegabytes * 1024L * 1024L;
        if (string.IsNullOrWhiteSpace(file.Content) || System.Text.Encoding.UTF8.GetByteCount(file.Content) > maximumBytes)
        {
            throw new DomainException($"The package file is empty or larger than {settings.Value.MaximumPackageMegabytes} MB.");
        }
        var calculatedChecksum = PackageContent.ChecksumOf(file.Content);
        if (!string.Equals(calculatedChecksum, file.Checksum, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The checksum of the package does not match its content. The file was changed or damaged; it is not loaded.");
        }
        var content = PackageContent.FromJson(file.Content);
        foreach (var itemKind in content.Items.Select(packageItem => packageItem.Kind).Distinct())
        {
            // Refuses packages with kinds of items this system cannot deploy.
            handlers.For(itemKind);
        }
        var siteCode = await site.SiteCodeAsync(cancellationToken);
        var existing = await db.DeploymentPackages
            .Include(package => package.Dependencies)
            .FirstOrDefaultAsync(
                package => package.ProjectCode == content.ProjectCode && package.BuildNumber == content.BuildNumber && package.SourceSite == content.SourceSite,
                cancellationToken);
        if (existing is not null)
        {
            if (existing.Checksum == calculatedChecksum)
            {
                return ToDto(existing, content, []);
            }
            throw new ConflictException($"Build {content.BuildNumber} of project {content.ProjectCode} from site {content.SourceSite} is already here with different content.");
        }

        await UpdateImportedProjectAsync(content, siteCode, cancellationToken);
        var package = new DeploymentPackage(
            content.ProjectCode,
            content.ProjectName,
            content.BuildNumber,
            content.Method,
            origin,
            content.SourceSite,
            file.Content,
            calculatedChecksum,
            content.Items.Count,
            content.CaseReference,
            content.Note,
            content.CreatedBy,
            content.CreatedAtUtc);
        foreach (var requirement in content.Requirements)
        {
            package.AddDependency(requirement.ProjectCode, requirement.BuildNumber);
        }
        db.DeploymentPackages.Add(package);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(DeploymentPackage),
            package.Id.ToString(),
            $"{origin} package {package.ProjectCode} build {package.BuildNumber} from site {package.SourceSite}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(package, content, []);
    }

    /// <summary>
    /// The project definition travels with the package: here it appears as an imported, read-only project, so
    /// people see what the package belongs to. Packages from this site's own projects change nothing.
    /// </summary>
    private async Task UpdateImportedProjectAsync(PackageContent content, string localSiteCode, CancellationToken cancellationToken)
    {
        if (string.Equals(content.SourceSite, localSiteCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        var project = await db.DeploymentProjects
            .Include(candidate => candidate.Items)
            .Include(candidate => candidate.Requirements)
            .FirstOrDefaultAsync(candidate => candidate.Code == content.ProjectCode, cancellationToken);
        if (project is null)
        {
            project = new DeploymentProject(content.ProjectCode, content.ProjectName, content.ProjectDescription, null, content.SourceSite, isImported: true);
            db.DeploymentProjects.Add(project);
        }
        else if (!project.IsImported)
        {
            throw new ConflictException($"A project with code {content.ProjectCode} was made on this site; the package from site {content.SourceSite} cannot be taken in.");
        }
        project.UpdateFromImport(content.ProjectName, content.ProjectDescription, content.BuildNumber);
        project.ApplyImportedItems(content.Items);
    }

    private async Task<DeploymentPackage> LoadPackageAsync(Guid packageId, CancellationToken cancellationToken)
    {
        return await db.DeploymentPackages.AsNoTracking()
            .Include(package => package.Dependencies)
            .FirstOrDefaultAsync(package => package.Id == packageId, cancellationToken)
            ?? throw new NotFoundException(nameof(DeploymentPackage), packageId);
    }

    internal static PackageDto ToDto(DeploymentPackage package, PackageContent content, IReadOnlyList<DeployedOnDto> deployedOn)
    {
        return new PackageDto(
            package.Id,
            package.ProjectCode,
            package.ProjectName,
            package.BuildNumber,
            package.Method,
            package.Origin,
            package.SourceSite,
            package.Checksum,
            package.SizeBytes,
            package.CaseReference,
            package.Note,
            package.PackageCreatedBy,
            package.PackageCreatedAtUtc,
            content.Items.Select(item => new PackageItemDto(item.Kind, item.Code, item.Name, item.ContentHash)).ToList(),
            package.Dependencies
                .OrderBy(dependency => dependency.RequiredProjectCode)
                .Select(dependency => new PackageDependencyDto(dependency.RequiredProjectCode, dependency.RequiredBuildNumber))
                .ToList(),
            deployedOn);
    }
}
