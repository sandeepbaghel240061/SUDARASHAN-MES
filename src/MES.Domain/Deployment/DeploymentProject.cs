using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>
/// A project is the table of contents of what is transported together, for example "Final assembly line 3" with
/// its processes and rules. Packages are generated from a project. A project can require other projects (their
/// packages must be in place first). A project that arrived from another site is imported: it is read-only here
/// and can only be changed where it was made.
/// </summary>
public class DeploymentProject : TenantEntity
{
    private readonly List<DeploymentProjectItem> items = [];
    private readonly List<DeploymentProjectRequirement> requirements = [];

    private DeploymentProject() { }

    public DeploymentProject(string code, string name, string? description, string? folderPath, string ownerSiteCode, bool isImported)
    {
        Code = Guard.Code(code, "Project code");
        OwnerSiteCode = Guard.Required(ownerSiteCode, "Owner site", 50);
        IsImported = isImported;
        ApplyHeader(name, description, folderPath);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>Folder used to organize projects, for example "Release 2/Assembly". Parts are separated by a slash.</summary>
    public string? FolderPath { get; private set; }
    /// <summary>The site the project was made on. Only that site can change it.</summary>
    public string OwnerSiteCode { get; private set; } = default!;
    public bool IsImported { get; private set; }
    /// <summary>Number of the newest package generated from this project.</summary>
    public int LastBuildNumber { get; private set; }

    public IReadOnlyList<DeploymentProjectItem> Items => items;
    public IReadOnlyList<DeploymentProjectRequirement> Requirements => requirements;

    public void Update(string name, string? description, string? folderPath)
    {
        DemandEditable();
        ApplyHeader(name, description, folderPath);
    }

    /// <summary>
    /// Brings an imported project up to date with the project definition that came with a package. Not allowed for
    /// projects made on this site.
    /// </summary>
    public void UpdateFromImport(string name, string? description, int buildNumber)
    {
        if (!IsImported)
        {
            throw new DomainException($"Project {Code} was made on this site and is not changed by an import.");
        }
        ApplyHeader(name, description, FolderPath);
        LastBuildNumber = Math.Max(LastBuildNumber, buildNumber);
    }

    /// <summary>Adds the items listed in the project definition of an imported package. Items already present stay.</summary>
    public void ApplyImportedItems(IEnumerable<PackageItem> packageItems)
    {
        if (!IsImported)
        {
            throw new DomainException($"Project {Code} was made on this site and is not changed by an import.");
        }
        foreach (var packageItem in packageItems)
        {
            var existing = items.FirstOrDefault(item => item.Kind == packageItem.Kind && item.ItemCode == packageItem.Code);
            if (existing is null)
            {
                items.Add(new DeploymentProjectItem(Id, packageItem.Kind, packageItem.Code, packageItem.Name, isAutomaticDependency: false));
            }
            else
            {
                existing.RefreshName(packageItem.Name);
            }
        }
    }

    public DeploymentProjectItem AddItem(DeploymentItemKind kind, string itemCode, string itemName, bool isAutomaticDependency)
    {
        DemandEditable();
        var code = Guard.Code(itemCode, "Item code");
        var existing = items.FirstOrDefault(item => item.Kind == kind && item.ItemCode == code);
        if (existing is not null)
        {
            if (!isAutomaticDependency)
            {
                existing.ConfirmManually();
            }
            return existing;
        }
        if (items.Count >= 2000)
        {
            throw new DomainException("A project can hold at most 2000 items. Split it into several projects.");
        }
        var item = new DeploymentProjectItem(Id, kind, code, itemName, isAutomaticDependency);
        items.Add(item);
        return item;
    }

    public void RemoveItem(Guid itemId)
    {
        DemandEditable();
        var item = items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new DomainException("The item is not part of this project.");
        items.Remove(item);
    }

    public void SetItemIgnored(Guid itemId, bool isIgnored)
    {
        DemandEditable();
        var item = items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new DomainException("The item is not part of this project.");
        item.SetStatus(isIgnored ? ProjectItemStatus.Ignored : ProjectItemStatus.Active);
    }

    public void AddRequirement(string requiredProjectCode)
    {
        DemandEditable();
        var code = Guard.Code(requiredProjectCode, "Required project");
        if (string.Equals(code, Code, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("A project cannot require itself.");
        }
        if (requirements.Any(requirement => requirement.RequiredProjectCode == code))
        {
            return;
        }
        requirements.Add(new DeploymentProjectRequirement(Id, code));
    }

    public void RemoveRequirement(string requiredProjectCode)
    {
        DemandEditable();
        var code = Guard.Code(requiredProjectCode, "Required project");
        var requirement = requirements.FirstOrDefault(candidate => candidate.RequiredProjectCode == code)
            ?? throw new DomainException($"Project {Code} does not require {code}.");
        requirements.Remove(requirement);
    }

    /// <summary>Takes the next build number for a package that is being generated.</summary>
    public int TakeNextBuildNumber()
    {
        LastBuildNumber++;
        return LastBuildNumber;
    }

    private void ApplyHeader(string name, string? description, string? folderPath)
    {
        Name = Guard.Required(name, "Name", 200);
        Description = Guard.Optional(description, "Description", 1000);
        var normalizedFolder = Guard.Optional(folderPath, "Folder", 300)?.Replace('\\', '/').Trim('/');
        FolderPath = string.IsNullOrWhiteSpace(normalizedFolder) ? null : normalizedFolder;
    }

    private void DemandEditable()
    {
        if (IsImported)
        {
            throw new DomainException($"Project {Code} was imported from site {OwnerSiteCode} and can only be changed there.");
        }
    }
}

/// <summary>One design item in a project, for example the process "ASSEMBLY-LINE-3".</summary>
public class DeploymentProjectItem : Entity
{
    private DeploymentProjectItem() { }

    internal DeploymentProjectItem(Guid projectId, DeploymentItemKind kind, string itemCode, string itemName, bool isAutomaticDependency)
    {
        DeploymentProjectId = projectId;
        Kind = kind;
        ItemCode = itemCode;
        ItemName = Guard.Required(itemName, "Item name", 200);
        Status = ProjectItemStatus.Active;
        IsAutomaticDependency = isAutomaticDependency;
    }

    public Guid DeploymentProjectId { get; private set; }
    public DeploymentItemKind Kind { get; private set; }
    public string ItemCode { get; private set; } = default!;
    public string ItemName { get; private set; } = default!;
    public ProjectItemStatus Status { get; private set; }
    /// <summary>Added by the system because another item needs it. Shown only on request.</summary>
    public bool IsAutomaticDependency { get; private set; }
    /// <summary>Content hash of the item when it was last put into a package.</summary>
    public string? LastPackagedHash { get; private set; }
    public int? LastPackagedBuild { get; private set; }

    internal void ConfirmManually() => IsAutomaticDependency = false;

    internal void SetStatus(ProjectItemStatus status) => Status = status;

    public void RefreshName(string itemName)
    {
        ItemName = Guard.Required(itemName, "Item name", 200);
    }

    public void MarkPackaged(string contentHash, int buildNumber)
    {
        LastPackagedHash = contentHash;
        LastPackagedBuild = buildNumber;
    }
}

/// <summary>A project that must be deployed before this one.</summary>
public class DeploymentProjectRequirement : Entity
{
    private DeploymentProjectRequirement() { }

    internal DeploymentProjectRequirement(Guid projectId, string requiredProjectCode)
    {
        DeploymentProjectId = projectId;
        RequiredProjectCode = requiredProjectCode;
    }

    public Guid DeploymentProjectId { get; private set; }
    public string RequiredProjectCode { get; private set; } = default!;
}
