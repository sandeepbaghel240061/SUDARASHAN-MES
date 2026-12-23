using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>
/// The unit that is transported: a frozen snapshot of the items of a project at one moment, with a checksum. A
/// package is generated from a project, loaded from a package file or received from another site, and never changes
/// afterwards. The items inside are kept in <see cref="ContentJson"/> (see PackageContent).
/// </summary>
public class DeploymentPackage : TenantEntity
{
    private readonly List<DeploymentPackageDependency> dependencies = [];

    private DeploymentPackage() { }

    public DeploymentPackage(
        string projectCode,
        string projectName,
        int buildNumber,
        PackageGenerationMethod method,
        PackageOrigin origin,
        string sourceSite,
        string contentJson,
        string checksum,
        int itemCount,
        string? caseReference,
        string? note,
        string createdBy,
        DateTimeOffset createdAtUtc)
    {
        ProjectCode = Guard.Code(projectCode, "Project code");
        ProjectName = Guard.Required(projectName, "Project name", 200);
        if (buildNumber < 1)
        {
            throw new DomainException("The build number must be 1 or more.");
        }
        BuildNumber = buildNumber;
        Method = method;
        Origin = origin;
        SourceSite = Guard.Required(sourceSite, "Source site", 50);
        ContentJson = Guard.Required(contentJson, "Content", int.MaxValue);
        Checksum = Guard.Required(checksum, "Checksum", 100);
        SizeBytes = System.Text.Encoding.UTF8.GetByteCount(contentJson);
        ItemCount = itemCount;
        CaseReference = Guard.Optional(caseReference, "Case reference", 100);
        Note = Guard.Optional(note, "Note", 1000);
        PackageCreatedBy = Guard.Required(createdBy, "Created by", 200);
        PackageCreatedAtUtc = createdAtUtc;
    }

    public string ProjectCode { get; private set; } = default!;
    public string ProjectName { get; private set; } = default!;
    public int BuildNumber { get; private set; }
    public PackageGenerationMethod Method { get; private set; }
    public PackageOrigin Origin { get; private set; }
    /// <summary>The site the package was generated on.</summary>
    public string SourceSite { get; private set; } = default!;
    public string ContentJson { get; private set; } = default!;
    /// <summary>SHA-256 over the content; checked whenever the package is loaded or deployed.</summary>
    public string Checksum { get; private set; } = default!;
    public int SizeBytes { get; private set; }
    public int ItemCount { get; private set; }
    /// <summary>Ticket or change request this package belongs to.</summary>
    public string? CaseReference { get; private set; }
    public string? Note { get; private set; }
    public string PackageCreatedBy { get; private set; } = default!;
    public DateTimeOffset PackageCreatedAtUtc { get; private set; }

    /// <summary>Packages that must be in place on an environment before this one can be deployed.</summary>
    public IReadOnlyList<DeploymentPackageDependency> Dependencies => dependencies;

    public void AddDependency(string requiredProjectCode, int requiredBuildNumber)
    {
        var code = Guard.Code(requiredProjectCode, "Required project");
        if (string.Equals(code, ProjectCode, StringComparison.OrdinalIgnoreCase) && requiredBuildNumber >= BuildNumber)
        {
            throw new DomainException("A package cannot depend on itself or on a later build.");
        }
        if (dependencies.Any(dependency => dependency.RequiredProjectCode == code && dependency.RequiredBuildNumber == requiredBuildNumber))
        {
            return;
        }
        dependencies.Add(new DeploymentPackageDependency(Id, code, requiredBuildNumber));
    }
}

/// <summary>A build of a project that must be deployed before the package that lists it.</summary>
public class DeploymentPackageDependency : Entity
{
    private DeploymentPackageDependency() { }

    internal DeploymentPackageDependency(Guid packageId, string requiredProjectCode, int requiredBuildNumber)
    {
        DeploymentPackageId = packageId;
        RequiredProjectCode = requiredProjectCode;
        RequiredBuildNumber = requiredBuildNumber;
    }

    public Guid DeploymentPackageId { get; private set; }
    public string RequiredProjectCode { get; private set; } = default!;
    public int RequiredBuildNumber { get; private set; }
}
