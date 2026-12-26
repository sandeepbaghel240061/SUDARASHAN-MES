namespace MES.Licensing;

/// <summary>
/// One licensable part of the MES. A licence lists the codes of the modules the customer bought. Core features
/// (sign-in, organization, master data...) belong to every installation and are not listed in a licence.
/// </summary>
public sealed record LicenceFeature(
    string Code,
    string Name,
    string Description,
    string Group,
    bool IsCore,
    bool WritableWhenReadOnly,
    IReadOnlyList<string> ApiPrefixes,
    IReadOnlyList<string> PortalPrefixes);

/// <summary>What a request path belongs to, as far as the licence is concerned.</summary>
public sealed record LicenceFeatureMatch(LicenceFeature? Feature, bool IsKnown)
{
    public static readonly LicenceFeatureMatch Unknown = new(null, false);
}

/// <summary>
/// The catalog of every licensable module and the routes that belong to each. A test makes sure that every route of
/// the API is classified here, so a new endpoint cannot slip through unlicensed by accident.
/// </summary>
public static class LicenceFeatures
{
    public const string Platform = "Platform";
    public const string Organization = "Organization";
    public const string MasterData = "MasterData";
    public const string ReasonCodes = "ReasonCodes";
    public const string Engineering = "Engineering";
    public const string Production = "Production";
    public const string Inventory = "Inventory";
    public const string Quality = "Quality";
    public const string Maintenance = "Maintenance";
    public const string Workforce = "Workforce";
    public const string MachineIntegration = "MachineIntegration";
    public const string ProcessEngine = "ProcessEngine";
    public const string Integration = "Integration";
    public const string Automotive = "Automotive";
    public const string Pharmaceutical = "Pharmaceutical";
    public const string Electronics = "Electronics";
    public const string ElectronicRecords = "ElectronicRecords";
    public const string Models3D = "Models3D";
    public const string Reporting = "Reporting";
    public const string Analytics = "Analytics";
    public const string Rework = "Rework";
    public const string Kitting = "Kitting";
    public const string Serialization = "Serialization";
    public const string ProductProjects = "ProductProjects";
    public const string Shipping = "Shipping";
    public const string Recipes = "Recipes";
    public const string Energy = "Energy";
    public const string Wms = "Wms";
    public const string ShopSupport = "ShopSupport";
    public const string Dispensing = "Dispensing";
    public const string Operations = "Operations";
    public const string SupplierQuality = "SupplierQuality";
    public const string DocumentControl = "DocumentControl";
    public const string GlobalProcessManager = "GlobalProcessManager";

    public static IReadOnlyList<LicenceFeature> All { get; } = BuildAll();

    /// <summary>The modules that a licence can switch on or off (everything that is not core).</summary>
    public static IReadOnlyList<LicenceFeature> Licensable { get; } = All.Where(feature => !feature.IsCore).ToList();

    public static LicenceFeature? Find(string code)
    {
        return All.FirstOrDefault(feature => string.Equals(feature.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Finds the module of an API path such as /api/v1/quality/inspections. Everything after /api/v1 is looked at.</summary>
    public static LicenceFeatureMatch ResolveApiPath(string? requestPath)
    {
        var segments = SplitSegments(requestPath);
        if (segments.Length >= 2 && segments[0] == "api" && segments[1] == "v1")
        {
            segments = segments[2..];
        }
        if (segments.Length == 0)
        {
            return LicenceFeatureMatch.Unknown;
        }

        // Two routes live under another module's prefix but belong to a different module.
        if (segments.Length >= 4 && segments[0] == "production" && segments[1] == "operations" && segments[3] == "checkpoints")
        {
            return Match(Quality);
        }
        if (segments.Length >= 4 && segments[0] == "production" && segments[1] == "orders" && segments[3] == "material")
        {
            return Match(Inventory);
        }
        return FindByPrefix(segments[0], useApiPrefixes: true);
    }

    /// <summary>Finds the module of a portal screen such as /quality/inspections.</summary>
    public static LicenceFeatureMatch ResolvePortalRoute(string? routePath)
    {
        var segments = SplitSegments(routePath);
        if (segments.Length == 0)
        {
            return LicenceFeatureMatch.Unknown;
        }
        return FindByPrefix(segments[0], useApiPrefixes: false);
    }

    private static LicenceFeatureMatch FindByPrefix(string firstSegment, bool useApiPrefixes)
    {
        foreach (var feature in All)
        {
            var prefixes = useApiPrefixes ? feature.ApiPrefixes : feature.PortalPrefixes;
            if (prefixes.Any(prefix => string.Equals(prefix, firstSegment, StringComparison.OrdinalIgnoreCase)))
            {
                return new LicenceFeatureMatch(feature, true);
            }
        }
        return LicenceFeatureMatch.Unknown;
    }

    private static LicenceFeatureMatch Match(string code)
    {
        return new LicenceFeatureMatch(Find(code), true);
    }

    private static string[] SplitSegments(string? path)
    {
        return (path ?? "")
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(segment => segment.ToLowerInvariant())
            .ToArray();
    }

    private static LicenceFeature Core(string code, string name, string description, bool writableWhenReadOnly, string[] apiPrefixes, string[] portalPrefixes)
    {
        return new LicenceFeature(code, name, description, "Core", true, writableWhenReadOnly, apiPrefixes, portalPrefixes);
    }

    private static LicenceFeature Module(string code, string name, string description, string group, string[] apiPrefixes, string[] portalPrefixes)
    {
        return new LicenceFeature(code, name, description, group, false, false, apiPrefixes, portalPrefixes);
    }

    private static IReadOnlyList<LicenceFeature> BuildAll()
    {
        return
        [
            Core(Platform, "Platform", "Sign-in, users, roles, audit trail, configuration and system information. Always available, also when the licence has expired, so that administrators can sign in and load a new licence.",
                writableWhenReadOnly: true,
                ["auth", "users", "roles", "permissions", "audit", "system", "configuration", "licence", "edge", "working-context"],
                ["account", "security", "audit", "system", "configuration", "help", "licence"]),
            Core(Organization, "Organization", "Company, plants, lines, machines and warehouses.", false, ["organization", "organization-access"], ["organization"]),
            Core(MasterData, "Master data", "Products, materials, units, operations, suppliers, customers and Excel import and export.", false, ["master-data", "excel"], ["master-data"]),
            Core(ReasonCodes, "Reason codes", "The shared catalog of reason codes used by all modules.", false, ["reason-codes"], ["reason-codes"]),

            Module(Engineering, "Product engineering", "Bills of materials, routings, change orders, equipment and resources.", "Engineering", ["engineering"], ["engineering"]),
            Module(Production, "Production execution", "Production orders, dispatching, operation execution, work instructions and the shop floor terminal.", "Production", ["production", "work-orders", "orders"], ["production"]),
            Module(Inventory, "Material and traceability", "Stock, warehouse movements, lots, serial numbers and genealogy.", "Production", ["inventory", "traceability"], ["inventory", "traceability"]),
            Module(Kitting, "Kitting", "Kits and picking for orders.", "Production", ["kits"], ["kits"]),
            Module(Serialization, "Serialization", "Serial number schemes, defect levels and unit tracking.", "Production", ["serialization"], ["serial-schemes", "defect-levels"]),
            Module(Rework, "Rework and repair", "Rework orders, repair steps and scrap decisions.", "Production", ["rework"], ["rework"]),
            Module(Shipping, "Packaging and shipping", "Pack units, shipments and shipping documents.", "Production", ["shipping"], ["shipping"]),
            Module(Recipes, "Recipes and batches", "Process recipes, batch records and batch execution.", "Production", ["recipes", "batches"], ["recipes", "batches"]),
            Module(ProductProjects, "Product projects", "Sample products followed end to end, projects and solutions.", "Production", ["product-projects"], ["product-projects"]),

            Module(Quality, "Quality management", "Inspection plans, inspections, nonconformances, CAPA and statistical process control.", "Quality", ["quality", "inspections", "nonconformances", "capa", "plans"], ["quality"]),
            Module(SupplierQuality, "Supplier quality", "Supplier scorecards, incoming quality and supplier corrective actions.", "Quality", ["supplier-quality"], ["supplier-quality"]),
            Module(DocumentControl, "Document control", "Controlled documents, revisions and acknowledgements.", "Quality", ["documents"], ["documents"]),
            Module(ElectronicRecords, "Electronic manufacturing records", "Electronic records with signatures for regulated production.", "Quality", ["electronic-records", "signature-definitions"], ["electronic-records"]),
            Module(Models3D, "3D models and 3D defects", "3D work instructions and quality defects placed on 3D models.", "Quality", ["models-3d", "model-defects", "models"], ["models-3d", "model-defects"]),

            Module(Maintenance, "Maintenance and calibration", "Maintenance plans, work orders, calibration and tool management.", "Equipment", ["maintenance", "calibrations", "tools"], ["maintenance"]),
            Module(Workforce, "Workforce", "Skills, qualifications and labor tracking.", "Equipment", ["workforce"], ["workforce"]),
            Module(Operations, "Operations cockpit, containment, compliance reports", "Plant cockpit, containment cases and Part 11 / data subject reports.", "Production", ["cockpit", "containment", "compliance"], ["cockpit", "containment", "compliance"]),
            Module(Dispensing, "Weighing and dispensing", "Weigh recipe ingredients on calibrated scales with lot check and confirmation.", "Production", ["dispensing"], ["dispensing"]),
            Module(ShopSupport, "Time and labor, labels, issues", "Clock in and out, label printing and shop floor issue management.", "Production", ["time-labor", "labels", "issues"], ["time-labor", "labels", "issues"]),
            Module(Wms, "Warehouse management", "Receiving, putaway, picking, replenishment and cycle counting.", "Production", ["wms"], ["wms"]),
            Module(Energy, "Energy management", "Energy meters and consumption per order and machine.", "Equipment", ["energy"], ["energy"]),
            Module(MachineIntegration, "Machine integration and Andon", "Edge gateways, machine connections, live monitoring, alarms, Andon, notifications and the Machine Integrator.", "Equipment", ["machines", "andon", "notifications", "integrator"], ["machines", "andon", "notifications", "integrator"]),

            Module(ProcessEngine, "Process Builder, workflow and rule engine", "Visual processes, workflow engine, business rules and custom items such as tables, functions and forms.", "Platform", ["processes", "rules", "custom", "flows", "definitions"], ["forms", "projects"]),
            Module(Integration, "ERP, PLM and external integration", "Connections, inbound and outbound messages and mappings.", "Platform", ["integration", "connections", "messages", "inbound"], ["integration"]),
            Module(GlobalProcessManager, "Global Process Manager", "Deployment of processes and rules to several installations.", "Platform", ["deployment", "environments", "packages", "services"], []),
            Module(Reporting, "Reporting", "Reports, datasets, saved reports and exports.", "Analytics", ["reporting", "reports", "saved"], ["reporting"]),
            Module(Analytics, "Analytics and digital twin", "Dashboards, OEE, analysis and the AI service.", "Analytics", ["analytics"], ["analytics"]),

            Module(Automotive, "Automotive package", "FMEA, PPAP and related automotive quality tools.", "Industry packages", ["automotive", "fmea", "ppap"], ["automotive"]),
            Module(Pharmaceutical, "Pharmaceutical package", "Batch review and pharmaceutical records.", "Industry packages", ["pharmaceutical", "batch-reviews"], ["pharmaceutical"]),
            Module(Electronics, "Electronics package", "Moisture sensitive items, solder paste and electronics production tools.", "Industry packages", ["electronics", "moisture-items", "solder-paste"], ["electronics"]),
        ];
    }
}
