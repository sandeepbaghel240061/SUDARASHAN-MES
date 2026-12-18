namespace MES.Shared.Security;

/// <summary>Roles seeded on first start. System roles cannot be deleted.</summary>
public static class SystemRoles
{
    public const string Administrator = "SystemAdministrator";
    public const string PlantManager = "PlantManager";
    public const string Engineer = "ManufacturingEngineer";
    public const string QualityManager = "QualityManager";
    public const string Auditor = "Auditor";
    public const string Operator = "Operator";

    public static IReadOnlyDictionary<string, (string Description, string[] Permissions)> Defaults { get; } =
        new Dictionary<string, (string, string[])>
        {
            [Administrator] = ("Full administrative access", Permissions.All.Select(p => p.Name).ToArray()),
            [PlantManager] = ("Manages plant organization and configuration",
            [
                Permissions.Organization.Read, Permissions.Organization.Manage,
                Permissions.Configuration.Read, Permissions.Configuration.Manage,
                Permissions.MasterData.Read, Permissions.Users.Read, Permissions.System.Read,
            ]),
            [Engineer] = ("Maintains master data",
            [
                Permissions.Organization.Read, Permissions.MasterData.Read, Permissions.MasterData.Manage,
                Permissions.MasterData.Import, Permissions.Configuration.Read,
            ]),
            [QualityManager] = ("Approves product revisions",
            [
                Permissions.Organization.Read, Permissions.MasterData.Read, Permissions.MasterData.Approve,
                Permissions.Audit.Read,
            ]),
            [Auditor] = ("Read-only access including the audit trail",
            [
                Permissions.Organization.Read, Permissions.MasterData.Read, Permissions.Configuration.Read,
                Permissions.Users.Read, Permissions.Roles.Read, Permissions.Audit.Read, Permissions.System.Read,
            ]),
            [Operator] = ("Shop-floor operator", [Permissions.Organization.Read, Permissions.MasterData.Read]),
        };
}
