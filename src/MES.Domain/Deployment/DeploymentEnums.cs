namespace MES.Domain.Deployment;

/// <summary>The role of an environment in the path from design to production.</summary>
public enum EnvironmentKind
{
    Development = 1,
    Test = 2,
    Production = 3,
}

/// <summary>The kinds of design items the Global Process Manager can transport.</summary>
public enum DeploymentItemKind
{
    /// <summary>A process definition with its released design (see the Process Builder).</summary>
    ProcessDefinition = 1,
    /// <summary>A business rule (see the rule engine).</summary>
    BusinessRule = 2,
    /// <summary>A custom table, function, operation, form or a whole project made in the Process Builder. The code is KIND/CODE, for example TABLE/ASM-BUILDS.</summary>
    CustomItem = 3,
}

/// <summary>Whether a project item is taken into packages.</summary>
public enum ProjectItemStatus
{
    Active = 1,
    /// <summary>Kept in the project but left out of packages.</summary>
    Ignored = 2,
}

/// <summary>How the content of a package was chosen when it was generated.</summary>
public enum PackageGenerationMethod
{
    /// <summary>Every active item of the project. Always the first package that is deployed on an environment.</summary>
    Everything = 1,
    /// <summary>Only the items that are new or changed since the previous package of the project.</summary>
    LatestChanges = 2,
    /// <summary>All items that are new or changed since the last Everything package.</summary>
    AllChanges = 3,
    /// <summary>Only the items the person picked.</summary>
    FromSelection = 4,
}

/// <summary>How a package reached this system.</summary>
public enum PackageOrigin
{
    Generated = 1,
    /// <summary>Read from a package file.</summary>
    Loaded = 2,
    /// <summary>Sent by another system.</summary>
    Received = 3,
}

public enum DeploymentActionType
{
    Deploy = 1,
    /// <summary>Deploys again only the items that failed before.</summary>
    Redeploy = 2,
    /// <summary>Hands the package over to another system (and optionally deploys it there).</summary>
    Send = 3,
    /// <summary>Records that the package content is already in place, without changing anything.</summary>
    MarkAsDeployed = 4,
    /// <summary>Puts every item of an earlier deployment back to what it was before.</summary>
    Rollback = 5,
}

public enum DeploymentActionStatus
{
    /// <summary>Approved (or no approval needed) and waiting for its time to run, which may be right now.</summary>
    Scheduled = 1,
    /// <summary>Waiting for the sign-off of a second person (environments that need approval).</summary>
    PendingApproval = 2,
    Rejected = 3,
    Succeeded = 4,
    /// <summary>Some items could not be deployed. Redeploy tries only those again.</summary>
    Failed = 5,
    /// <summary>A rollback restored the state from before this action.</summary>
    RolledBack = 6,
    Cancelled = 7,
}

/// <summary>What deploying did to one item.</summary>
public enum ItemOutcome
{
    Created = 1,
    Updated = 2,
    /// <summary>The environment already had exactly this content.</summary>
    Unchanged = 3,
    /// <summary>Not deployed on purpose, for example because the item was changed locally.</summary>
    Skipped = 4,
    Failed = 5,
    /// <summary>Put back by a rollback.</summary>
    Restored = 6,
}

/// <summary>Where one environment stands for one project compared with the newest package.</summary>
public enum LandscapeState
{
    NotDeployed = 1,
    Behind = 2,
    UpToDate = 3,
}

/// <summary>The kinds of services the Global Process Manager keeps track of.</summary>
public enum ServiceKind
{
    /// <summary>An MES API instance. It receives packages and holds the processes and rules.</summary>
    MesApi = 1,
    /// <summary>The portal (web application).</summary>
    Portal = 2,
    ProcessBuilder = 3,
    /// <summary>A rule engine or process engine host that runs apart from the API.</summary>
    RuleEngine = 4,
    /// <summary>An integration service (ERP, PLM and other connections).</summary>
    Integration = 5,
    /// <summary>The edge gateway or another machine-side service.</summary>
    EdgeGateway = 6,
    /// <summary>Anything else that should show up in the hub.</summary>
    Other = 7,
}

/// <summary>What the last health check of a service found.</summary>
public enum ServiceHealth
{
    /// <summary>Not checked yet.</summary>
    Unknown = 1,
    Healthy = 2,
    /// <summary>It answers, but with a warning or after failing a few times.</summary>
    Degraded = 3,
    Down = 4,
}

/// <summary>Whether the service holds the builds the hub expects it to hold.</summary>
public enum ServiceSyncStatus
{
    /// <summary>The service has not reported its builds yet.</summary>
    Unknown = 1,
    InSync = 2,
    /// <summary>At least one project differs from what the hub expects (older, newer or missing).</summary>
    Drifted = 3,
    /// <summary>The service cannot be reached, so its state is not known.</summary>
    Unreachable = 4,
    /// <summary>The service does not hold packages; it reads processes and rules from an API and only its health counts.</summary>
    NotApplicable = 5,
}
