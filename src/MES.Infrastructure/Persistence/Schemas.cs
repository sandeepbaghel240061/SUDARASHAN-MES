namespace MES.Infrastructure.Persistence;

/// <summary>
/// Logical database schemas (spec section 30). Phase 1 creates tables in Security, Organization,
/// MasterData, Configuration and Audit; the remaining schemas are reserved by migration and filled
/// by later phases.
/// </summary>
public static class Schemas
{
    public const string Security = "security";
    public const string Organization = "organization";
    public const string MasterData = "masterdata";
    public const string Engineering = "engineering";
    public const string Bom = "bom";
    public const string Routing = "routing";
    public const string ProcessEngine = "processengine";
    public const string Production = "production";
    public const string Machine = "machine";
    public const string Automation = "automation";
    public const string Automotive = "automotive";
    public const string Pharmaceutical = "pharmaceutical";
    public const string ElectronicRecords = "emr";
    public const string Electronics = "electronics";
    public const string Models3D = "models3d";
    public const string ModelDefects = "modeldefects";
    public const string Rework = "rework";
    public const string Kitting = "kitting";
    public const string Shipping = "shipping";
    public const string Recipes = "recipes";
    public const string Energy = "energy";
    public const string Wms = "wms";
    public const string Shop = "shop";
    public const string Dispensing = "dispensing";
    public const string Operations = "ops";
    public const string SupplierQuality = "supplierquality";
    public const string Documents = "documents";
    public const string Serialization = "serialization";
    public const string Deployment = "gpm";
    public const string Custom = "custom";
    public const string Quality = "quality";
    public const string ReasonCodes = "reasoncodes";
    public const string Maintenance = "maintenance";
    public const string Warehouse = "warehouse";
    public const string Material = "material";
    public const string Workforce = "workforce";
    public const string Traceability = "traceability";
    public const string Integration = "integration";
    public const string Reporting = "reporting";
    public const string Audit = "audit";
    public const string Configuration = "configuration";
    public const string Notification = "notification";

    public static readonly string[] All =
    [
        Security, Organization, MasterData, Engineering, Bom, Routing, ProcessEngine, Production, Machine, Automation,
        Automotive, Pharmaceutical, ElectronicRecords, Electronics, Models3D, ModelDefects, Rework, Kitting, Shipping, Recipes, Energy, Wms, Shop, Dispensing, Operations, SupplierQuality, Documents, Serialization, Deployment, Custom, Quality, ReasonCodes, Maintenance, Warehouse, Material, Workforce, Traceability,
        Integration, Reporting, Audit, Configuration, Notification,
    ];

    /// <summary>Placeholder replaced with provider-specific SQL for "not soft-deleted" index filters.</summary>
    public const string NotDeletedFilterToken = "__NOT_DELETED__";

    /// <summary>"Not soft-deleted and column has a value": for unique indexes on optional columns (SQL Server
    /// otherwise allows only one NULL).</summary>
    public static string NotDeletedNotNullFilterToken(string column) => NotDeletedFilterToken + "|" + column;
}
