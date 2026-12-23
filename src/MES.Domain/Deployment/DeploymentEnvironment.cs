using MES.Domain.Common;

namespace MES.Domain.Deployment;

/// <summary>
/// A place packages are deployed on: this system (<see cref="IsLocal"/>) or another MES installation, usually one
/// per site or stage (development, test, production). The environment marked as primary collects the deployment
/// status of the others. Environments of stage Production can require a second person to approve each deployment.
/// </summary>
public class DeploymentEnvironment : TenantEntity
{
    private DeploymentEnvironment() { }

    public DeploymentEnvironment(
        string code,
        string name,
        EnvironmentKind kind,
        string? siteName,
        string? region,
        string? address,
        string? secretName,
        bool isLocal,
        bool isPrimary,
        bool requiresApproval)
    {
        Code = Guard.Code(code, "Environment code");
        IsActive = true;
        IsLocal = isLocal;
        Change(name, kind, siteName, region, address, secretName, isPrimary, requiresApproval);
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public EnvironmentKind Kind { get; private set; }
    public string? SiteName { get; private set; }
    public string? Region { get; private set; }
    /// <summary>Base address of the other installation's API, for example https://mes-berlin.example.test. Empty for this system.</summary>
    public string? Address { get; private set; }
    /// <summary>
    /// Name of the secret that holds the sign-in token for the other installation. The value is set in the server
    /// configuration under Deployment:Secrets:&lt;name&gt; and is never stored in the database.
    /// </summary>
    public string? SecretName { get; private set; }
    /// <summary>True for this installation. Packages are deployed here directly.</summary>
    public bool IsLocal { get; private set; }
    /// <summary>The installation that collects deployment notifications from the others.</summary>
    public bool IsPrimary { get; private set; }
    /// <summary>Every deployment on this environment needs the sign-off of a second person.</summary>
    public bool RequiresApproval { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset? LastNotificationAtUtc { get; private set; }

    public void Change(
        string name,
        EnvironmentKind kind,
        string? siteName,
        string? region,
        string? address,
        string? secretName,
        bool isPrimary,
        bool requiresApproval)
    {
        Name = Guard.Required(name, "Name", 200);
        Kind = kind;
        SiteName = Guard.Optional(siteName, "Site", 100);
        Region = Guard.Optional(region, "Region", 100);
        Address = Guard.Optional(address, "Address", 500);
        SecretName = Guard.Optional(secretName, "Secret name", 100);
        IsPrimary = isPrimary;
        RequiresApproval = requiresApproval;
        if (!IsLocal && Address is null)
        {
            throw new DomainException("An environment that is not this system needs the address of its API.");
        }
        if (Address is not null)
        {
            var addressIsValid = Uri.TryCreate(Address, UriKind.Absolute, out var parsedAddress)
                && (parsedAddress.Scheme == Uri.UriSchemeHttp || parsedAddress.Scheme == Uri.UriSchemeHttps);
            if (!addressIsValid)
            {
                throw new DomainException("The address must be a full web address such as https://mes-berlin.example.test.");
            }
        }
    }

    public void SetActive(bool isActive)
    {
        if (!isActive && IsLocal)
        {
            throw new DomainException("The environment of this system cannot be switched off.");
        }
        IsActive = isActive;
    }

    public void NoteNotification(DateTimeOffset now)
    {
        LastNotificationAtUtc = now;
    }
}

/// <summary>
/// The build of a project that is currently in place on an environment: the matrix behind the global deployment
/// view. Local deployments write it directly; deployments on other installations arrive as notifications.
/// </summary>
public class EnvironmentBuild : TenantEntity
{
    private EnvironmentBuild() { }

    public EnvironmentBuild(Guid environmentId, string projectCode, int buildNumber, DateTimeOffset deployedAtUtc, string deployedBy)
    {
        EnvironmentId = environmentId;
        ProjectCode = Guard.Code(projectCode, "Project code");
        Update(buildNumber, deployedAtUtc, deployedBy);
    }

    public Guid EnvironmentId { get; private set; }
    public string ProjectCode { get; private set; } = default!;
    public int BuildNumber { get; private set; }
    public DateTimeOffset DeployedAtUtc { get; private set; }
    public string DeployedBy { get; private set; } = default!;

    public void Update(int buildNumber, DateTimeOffset deployedAtUtc, string deployedBy)
    {
        if (buildNumber < 1)
        {
            throw new DomainException("The build number must be 1 or more.");
        }
        BuildNumber = buildNumber;
        DeployedAtUtc = deployedAtUtc;
        DeployedBy = Guard.Required(deployedBy, "Deployed by", 200);
    }
}

/// <summary>
/// What the Global Process Manager last put in place for one item on this system, with the content hash. If the item
/// is changed locally afterwards, its current hash no longer matches: that is a local override, and the next
/// deployment leaves it alone unless the person chooses to overwrite local changes.
/// </summary>
public class DeployedItem : TenantEntity
{
    private DeployedItem() { }

    public DeployedItem(DeploymentItemKind kind, string itemCode, string contentHash, string projectCode, int buildNumber, string sourceSite, DateTimeOffset now)
    {
        Kind = kind;
        ItemCode = Guard.Code(itemCode, "Item code");
        Update(contentHash, projectCode, buildNumber, sourceSite, now);
    }

    public DeploymentItemKind Kind { get; private set; }
    public string ItemCode { get; private set; } = default!;
    public string ContentHash { get; private set; } = default!;
    public string ProjectCode { get; private set; } = default!;
    public int BuildNumber { get; private set; }
    /// <summary>The code of the site the content came from.</summary>
    public string SourceSite { get; private set; } = default!;
    public DateTimeOffset DeployedAtUtc { get; private set; }

    public void Update(string contentHash, string projectCode, int buildNumber, string sourceSite, DateTimeOffset now)
    {
        ContentHash = Guard.Required(contentHash, "Content hash", 100);
        ProjectCode = Guard.Code(projectCode, "Project code");
        BuildNumber = buildNumber;
        SourceSite = Guard.Required(sourceSite, "Source site", 50);
        DeployedAtUtc = now;
    }
}
