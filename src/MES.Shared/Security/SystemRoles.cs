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
    public const string ProductionPlanner = "ProductionPlanner";
    public const string ProductionSupervisor = "ProductionSupervisor";
    public const string TeamLeader = "TeamLeader";
    public const string MaintenanceTechnician = "MaintenanceTechnician";
    public const string StoreKeeper = "StoreKeeper";

    public static IReadOnlyDictionary<string, (string Description, string[] Permissions)> Defaults { get; } =
        new Dictionary<string, (string, string[])>
        {
            [Administrator] = ("Full administrative access", Permissions.All
                .Select(permissionDescriptor => permissionDescriptor.Name)
                .ToArray()),
            [PlantManager] = ("Manages plant organization and configuration",
            [
                Permissions.Organization.Read,
                Permissions.Organization.Manage,
                Permissions.Configuration.Read,
                Permissions.Configuration.Manage,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Users.Read,
                Permissions.System.Read,
                Permissions.Production.Read,
                Permissions.Production.Plan,
                Permissions.Production.Execute,
                Permissions.Production.Supervise,
                Permissions.Machines.Read,
                Permissions.Machines.Configure,
                Permissions.Machines.Operate,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
                Permissions.Andon.Respond,
                Permissions.Andon.Configure,
                Permissions.Inventory.Read,
                Permissions.Inventory.Move,
                Permissions.Inventory.Adjust,
                Permissions.Traceability.Read,
            ]),
            [Engineer] = ("Maintains master data, BOMs, routings and engineering changes",
            [
                Permissions.Organization.Read, Permissions.MasterData.Read, Permissions.MasterData.Manage,
                Permissions.MasterData.Import, Permissions.Configuration.Read,
                Permissions.Engineering.Read, Permissions.Engineering.Manage, Permissions.Production.Read,
                Permissions.Machines.Read, Permissions.Machines.Configure, Permissions.Andon.Read,
                Permissions.Inventory.Read, Permissions.Traceability.Read,
            ]),
            [QualityManager] = ("Approves product, BOM and routing revisions and engineering changes",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.MasterData.Approve,
                Permissions.Engineering.Read,
                Permissions.Engineering.Approve,
                Permissions.Audit.Read,
                Permissions.Production.Read,
                Permissions.Machines.Read,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
                Permissions.Andon.Respond,
                Permissions.Inventory.Read,
                Permissions.Inventory.Release,
                Permissions.Traceability.Read,
            ]),
            [Auditor] = ("Read-only access including the audit trail",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Configuration.Read,
                Permissions.Users.Read,
                Permissions.Roles.Read,
                Permissions.Audit.Read,
                Permissions.System.Read,
                Permissions.Production.Read,
                Permissions.Machines.Read,
                Permissions.Andon.Read,
                Permissions.Inventory.Read,
                Permissions.Traceability.Read,
            ]),
            [Operator] = ("Shop-floor operator",
            [
                Permissions.Organization.Read, Permissions.MasterData.Read, Permissions.Engineering.Read,
                Permissions.Production.Read, Permissions.Production.Execute,
                Permissions.Machines.Read, Permissions.Andon.Read, Permissions.Andon.Raise,
                Permissions.Inventory.Read, Permissions.Inventory.Move,
            ]),
            [ProductionPlanner] = ("Plans, schedules and dispatches production orders",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Configuration.Read,
                Permissions.Production.Read,
                Permissions.Production.Plan,
                Permissions.Machines.Read,
                Permissions.Andon.Read,
                Permissions.Inventory.Read,
                Permissions.Traceability.Read,
            ]),
            [ProductionSupervisor] = ("Runs the shift: dispatching, execution, holds, reversals, rework and order completion",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Configuration.Read,
                Permissions.Production.Read,
                Permissions.Production.Plan,
                Permissions.Production.Execute,
                Permissions.Production.Supervise,
                Permissions.Machines.Read,
                Permissions.Machines.Operate,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
                Permissions.Andon.Respond,
                Permissions.Inventory.Read,
                Permissions.Inventory.Move,
                Permissions.Inventory.Adjust,
                Permissions.Traceability.Read,
            ]),
            [TeamLeader] = ("First responder on the line: answers Andon calls and supports operators",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Production.Read,
                Permissions.Production.Execute,
                Permissions.Machines.Read,
                Permissions.Machines.Operate,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
                Permissions.Andon.Respond,
                Permissions.Inventory.Read,
                Permissions.Inventory.Move,
            ]),
            [MaintenanceTechnician] = ("Responds to machine alarms and maintenance Andon calls",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Production.Read,
                Permissions.Machines.Read,
                Permissions.Machines.Operate,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
                Permissions.Andon.Respond,
            ]),
            [StoreKeeper] = ("Receives, stores, moves and issues material and counts stock",
            [
                Permissions.Organization.Read,
                Permissions.MasterData.Read,
                Permissions.Engineering.Read,
                Permissions.Production.Read,
                Permissions.Inventory.Read,
                Permissions.Inventory.Move,
                Permissions.Inventory.Adjust,
                Permissions.Traceability.Read,
                Permissions.Andon.Read,
                Permissions.Andon.Raise,
            ]),
        };
}
