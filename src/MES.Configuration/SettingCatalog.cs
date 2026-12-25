namespace MES.Configuration;

/// <summary>
/// Every setting that this MES really reads, in the tabs the Configuration Manager shows. A setting that no part of
/// the product reads is not listed here. The default is what the product uses when nothing is stored.
/// </summary>
public static class SettingCatalog
{
    public const string VariablesKeyPrefix = "Variables:";

    private static readonly Lazy<IReadOnlyList<SettingsTab>> AllTabs = new(BuildTabs);

    public static IReadOnlyList<SettingsTab> Tabs => AllTabs.Value;

    public static IEnumerable<SettingDefinition> AllSettings =>
        Tabs.SelectMany(tab => tab.Groups).SelectMany(group => group.Settings);

    public static SettingDefinition? Find(string key)
    {
        return AllSettings.FirstOrDefault(setting => string.Equals(setting.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    // ----- small builders so that the catalog below reads like a list --------------------------------------------

    private static SettingDefinition Text(string key, string label, string description, string defaultValue = "",
        SettingConsumers consumers = SettingConsumers.Api, bool isRequired = false, bool needsRestart = true, string example = "")
        => new(key, label, description, SettingKind.Text, defaultValue, consumers, [], null, null, isRequired, needsRestart, example);

    private static SettingDefinition Url(string key, string label, string description, string defaultValue = "",
        SettingConsumers consumers = SettingConsumers.Api, bool isRequired = false, bool needsRestart = true, string example = "")
        => new(key, label, description, SettingKind.Url, defaultValue, consumers, [], null, null, isRequired, needsRestart, example);

    private static SettingDefinition Number(string key, string label, string description, double defaultValue,
        double minimum, double maximum, SettingConsumers consumers = SettingConsumers.Api, bool needsRestart = true)
        => new(key, label, description, SettingKind.Number, defaultValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            consumers, [], minimum, maximum, false, needsRestart, "");

    private static SettingDefinition Toggle(string key, string label, string description, bool defaultValue,
        SettingConsumers consumers = SettingConsumers.Api, bool needsRestart = true)
        => new(key, label, description, SettingKind.Toggle, defaultValue ? "true" : "false", consumers, [], null, null, false, needsRestart, "");

    private static SettingDefinition Secret(string key, string label, string description,
        SettingConsumers consumers = SettingConsumers.Api, bool needsRestart = true)
        => new(key, label, description, SettingKind.Secret, "", consumers, [], null, null, false, needsRestart, "");

    private static SettingDefinition Choice(string key, string label, string description, string defaultValue,
        string[] choices, SettingConsumers consumers = SettingConsumers.Api, bool needsRestart = true)
        => new(key, label, description, SettingKind.Choice, defaultValue, consumers, choices, null, null, true, needsRestart, "");

    private static SettingDefinition List(string key, string label, string description,
        SettingConsumers consumers = SettingConsumers.Api, string example = "")
        => new(key, label, description, SettingKind.List, "", consumers, [], null, null, false, true, example);

    private static SettingDefinition Directory(string key, string label, string description,
        SettingConsumers consumers = SettingConsumers.All, string example = "")
        => new(key, label, description, SettingKind.Directory, "", consumers, [], null, null, false, true, example);

    private static SettingGroup Group(string title, string description, params SettingDefinition[] settings)
        => new(title, description, settings);

    private static SettingsTab Tab(string id, string title, string description, SettingGroup[] groups,
        params ConnectionTestDefinition[] tests)
        => new(id, title, description, groups, tests);

    private static ConnectionTestDefinition Test(string id, string label, string description)
        => new(id, label, description);

    // ----- the tabs ------------------------------------------------------------------------------------------------

    private static IReadOnlyList<SettingsTab> BuildTabs()
    {
        return
        [
            BuildSystemTab(),
            BuildDatabaseTab(),
            BuildSecurityTab(),
            BuildMessagingTab(),
            BuildMachineTab(),
            BuildAnalyticsTab(),
            BuildIntegrationTab(),
            BuildProcessAndRulesTab(),
            BuildRetentionTab(),
            BuildStorageTab(),
            BuildPortalTab(),
            BuildMonitoringTab(),
            BuildStartupTab(),
        ];
    }

    private static SettingsTab BuildSystemTab() => Tab(
        "system", "System settings",
        "Where the parts of the MES run. The addresses you define here can be used in any value on any other tab with the syntax ${Name}, for example http://${AppAddress}:5101.",
        [
            Group("Web server address (portal)",
                "The DNS name (or IP address) of the computer that runs the MES portal. In a cluster or behind a load balancer use the name of the cluster or balancer. The Variables page of this tab lists WebAddress and AppAddress and any variable you add.",
                Url("MesApi:BaseUrl", "MES API address",
                    "The address of the MES API. The Process Builder and the Global Process Manager sign in here.",
                    "http://localhost:5101", SettingConsumers.ProcessBuilder | SettingConsumers.GlobalProcessManager, true, true,
                    "http://${AppAddress}:5101"),
                Url("GlobalProcessManager:Url", "Global Process Manager address",
                    "Shown as a link in the portal menu.", "http://localhost:5103", SettingConsumers.Portal, false, true,
                    "http://${WebAddress}:5103")),
            Group("Application server address",
                "The DNS name of the computer that runs the MES API and its background services.",
                Text("AllowedHosts", "Allowed host names",
                    "Host names the applications answer to. * means any. Separate several with a semicolon.", "*",
                    SettingConsumers.All, false, true, "${WebAddress};localhost"))
        ],
        Test("addresses", "Check the addresses", "Looks up the DNS name of WebAddress and AppAddress and asks the MES API whether it is running."));

    private static SettingsTab BuildDatabaseTab() => Tab(
        "database", "Database connections",
        "Two databases: the production database (PDS) holds the live data; the history database (ODS) receives completed and old data for history and reports. Passwords are stored encrypted and are never shown.",
        [
            Group("Database system", "Which database product the MES uses. Both databases use the same product.",
                Choice("Database:Provider", "Database product", "PostgreSql or SqlServer.", "PostgreSql", ["PostgreSql", "SqlServer"]),
                Toggle("Database:ApplyMigrationsOnStartup", "Update the database structure on start",
                    "When on, the API creates and updates the tables of the production database at startup.", true)),
            ..BuildConnectionGroups(),
        ],
        Test("pds", "Test production database (PDS)", "Opens a connection with the values above and reads the server version."),
        Test("ods", "Test history database (ODS)", "Opens a connection with the values above and reads the server version."));

    private static SettingGroup[] BuildConnectionGroups()
    {
        return
        [
            BuildConnectionGroup("Pds", "Production database (PDS)", "The live, operational database (connection name Mes).", "sudarshanPDS"),
            BuildConnectionGroup("Ods", "History database (ODS)", "The archive database for history and reports (connection name MesArchive). Leave the server empty to run without a history database.", "SudarshanODS"),
        ];
    }

    private static SettingGroup BuildConnectionGroup(string name, string title, string description, string defaultDatabase)
    {
        var prefix = $"{ConnectionStringComposer.SectionName}:{name}:";
        return Group(title, description,
            Text(prefix + "Server", "Server", "Host name, or host name\\instance for SQL Server.", "", SettingConsumers.Api | SettingConsumers.Portal, false, true, "${AppAddress}"),
            Number(prefix + "Port", "Port", "Leave 0 for the product default (5432 for PostgreSQL, 1433 for SQL Server).", 0, 0, 65535, SettingConsumers.Api | SettingConsumers.Portal),
            Text(prefix + "Database", "Database name", "The name of the database.", defaultDatabase, SettingConsumers.Api | SettingConsumers.Portal),
            Toggle(prefix + "IntegratedSecurity", "Use Windows sign-in (SQL Server only)", "Connect with the account that runs the service instead of a user name and password.", false, SettingConsumers.Api | SettingConsumers.Portal),
            Text(prefix + "UserName", "User name", "Database user. Not used with Windows sign-in.", "", SettingConsumers.Api | SettingConsumers.Portal),
            Secret(prefix + "Password", "Password", "The password of the database user.", SettingConsumers.Api | SettingConsumers.Portal),
            Toggle(prefix + "TrustServerCertificate", "Trust the server certificate", "Accept the certificate of the database server without checking the chain (test systems only).", false, SettingConsumers.Api | SettingConsumers.Portal),
            Secret(prefix + "ConnectionStringOverride", "Complete connection string (optional)", "If you fill this in, it is used as it is and the fields above are ignored.", SettingConsumers.Api | SettingConsumers.Portal));
    }

    private static SettingsTab BuildSecurityTab() => Tab(
        "security", "Security",
        "Sign-in tokens, password rules, lockout and where the encryption keys of the applications are kept.",
        [
            Group("Sign-in tokens (JWT)", "The API signs the access tokens of users with this key. Use a long random key; changing it signs everybody out.",
                Text("Jwt:Issuer", "Issuer", "Name written into every token.", "sudarashan-mes"),
                Text("Jwt:Audience", "Audience", "Who the token is meant for.", "sudarashan-mes-api"),
                Secret("Jwt:SigningKey", "Signing key", "At least 32 characters. The Generate button makes a strong random key."),
                Number("Jwt:AccessTokenMinutes", "Access token lifetime (minutes)", "How long a sign-in token is valid.", 30, 1, 1440),
                Number("Jwt:RefreshTokenDays", "Refresh token lifetime (days)", "How long a user can stay signed in without typing the password.", 7, 1, 90)),
            Group("Passwords and lockout", "Rules that the API applies to users.",
                Number("Security:Password:RequiredLength", "Minimum password length", "Shortest password allowed.", 10, 6, 128),
                Number("Security:Lockout:MaxFailedAttempts", "Failed sign-ins before lockout", "After this many wrong passwords the user is locked.", 5, 1, 20),
                Number("Security:Lockout:Minutes", "Lockout time (minutes)", "How long a locked user must wait.", 15, 1, 1440),
                Number("Security:LoginRateLimitPerMinute", "Sign-in attempts per minute and address", "Protects against password guessing from one computer.", 20, 1, 1000)),
            Group("Encryption keys", "Applications keep their cookie and anti-forgery keys here so that a restart or a second copy of the application keeps working.",
                Directory("DataProtection:KeysDirectory", "Keys directory", "An empty directory path means the keys are kept in memory only. Use a protected directory on the server.", SettingConsumers.All, "D:\\MES\\keys"))
        ],
        Test("keys", "Test keys directory", "Checks that the directory exists (or can be created) and that the service account can write in it."));

    private static SettingsTab BuildMessagingTab() => Tab(
        "messaging", "Messaging",
        "E-mail for notifications and escalations. E-mail is off while the host is empty.",
        [
            Group("Mail server (SMTP)", "The mail server that sends notifications of the MES.",
                Text("Notification:Smtp:Host", "Host", "Name of the SMTP server. Empty = e-mail off.", "", SettingConsumers.Api, false, true, "smtp.example.com"),
                Number("Notification:Smtp:Port", "Port", "587 for sign-in with TLS, 25 for plain relay.", 587, 1, 65535),
                Toggle("Notification:Smtp:EnableSsl", "Use TLS", "Encrypt the connection to the mail server.", true),
                Text("Notification:Smtp:UserName", "User name", "Empty = no sign-in."),
                Secret("Notification:Smtp:Password", "Password", "The password of the mail account."),
                Text("Notification:Smtp:From", "Sender address", "Shown as the sender of every mail.", "mes@localhost"),
                Number("Notification:Smtp:TimeoutSeconds", "Timeout (seconds)", "How long to wait for the mail server.", 30, 1, 600))
        ],
        Test("smtp", "Test mail server", "Connects to the server and reads its greeting; with an address entered it also sends a test mail."));

    private static SettingsTab BuildMachineTab() => Tab(
        "machines", "Machine integration",
        "How the MES talks to machines: the API side (history, write commands, gateway watch) and the edge gateways.",
        [
            Group("Machines and gateways", "Behaviour of the machine integration in the API.",
                Toggle("MachineIntegration:AllowSimulatedMachines", "Allow simulated machines", "Lets the API accept data from simulators. Never switch on in production.", false),
                Toggle("MachineIntegration:RunHousekeeping", "Run machine background work", "Gateway watch, write commands, archive of history. Switch on in one API instance only.", true),
                Number("MachineIntegration:GatewayOfflineAfterSeconds", "Gateway offline after (seconds)", "A gateway that is silent this long is shown offline.", 90, 10, 3600),
                Number("MachineIntegration:UploadIntervalMilliseconds", "Upload interval (ms)", "How often a gateway sends its samples.", 1000, 100, 60000),
                Number("MachineIntegration:MaximumSamplesPerUpload", "Largest upload (samples)", "A gateway sends at most this many samples at once.", 5000, 100, 100000),
                Number("MachineIntegration:ConfigurationCheckSeconds", "Gateway configuration check (seconds)", "How often a gateway asks for new configuration.", 30, 5, 3600),
                Number("MachineIntegration:WriteCommandLifetimeSeconds", "Write command lifetime (seconds)", "A command to a machine that is not collected in this time is dropped.", 60, 5, 3600)),
            Group("History", "How long machine data stays in the production database before it moves to the history database.",
                Number("MachineIntegration:LiveHistoryDays", "Days kept live", "Older machine history moves to the history database.", 7, 1, 3650),
                Number("MachineIntegration:TagHistoryRetentionDays", "Tag history kept (days)", "Tag values older than this are removed from the history database.", 90, 1, 36500),
                Number("MachineIntegration:EventRetentionDays", "Events kept (days)", "Machine events older than this are removed from the history database.", 365, 1, 36500),
                Number("MachineIntegration:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ],
        Test("opcua", "Test machine endpoint", "Opens a network connection to a machine address (host:port, for example the OPC UA server) entered next to the button."));

    private static SettingsTab BuildAnalyticsTab() => Tab(
        "analytics", "Analytics configuration",
        "The optional Python analytics service (forecasts, anomaly detection).",
        [
            Group("Python analytics service", "Off by default; the MES works without it.",
                Toggle("Analytics:PythonService:Enabled", "Use the Python service", "Switch on when the service is installed.", false),
                Url("Analytics:PythonService:BaseUrl", "Service address", "Where the Python service listens.", "http://localhost:5200", SettingConsumers.Api, false, true, "http://${AppAddress}:5200"),
                Number("Analytics:PythonService:TimeoutSeconds", "Timeout (seconds)", "How long the API waits for an answer.", 15, 1, 300))
        ],
        Test("analytics", "Test Python service", "Calls the address of the service and reports the answer."));

    private static SettingsTab BuildIntegrationTab() => Tab(
        "integration", "Integration",
        "Messages to and from ERP, PLM and other systems: which hosts may be called and how deliveries are retried.",
        [
            Group("Outgoing deliveries", "Security rules and retry behaviour of the integration outbox.",
                List("Integration:AllowedHosts", "Allowed target hosts", "The integration may only call these hosts (one per line). Empty = no outgoing calls.", SettingConsumers.Api, "erp.example.com"),
                Toggle("Integration:AllowInsecureHttp", "Allow plain http", "Allow targets without TLS. Only for test systems.", false),
                Toggle("Integration:RunHousekeeping", "Run delivery and archive work", "Switch on in one API instance only.", true),
                Number("Integration:IntervalSeconds", "Delivery interval (seconds)", "How often the outbox is processed.", 10, 1, 3600),
                Number("Integration:DeliveryBatchSize", "Deliveries per round", "Messages sent in one round.", 50, 1, 1000),
                Number("Integration:MaximumAttempts", "Attempts per message", "After this many failures a message is marked failed.", 6, 1, 100),
                Number("Integration:LiveMessageDays", "Days kept live", "Older messages move to the history database.", 30, 1, 3650),
                Number("Integration:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 1000, 100, 100000))
        ],
        Test("http", "Test a web address", "Calls an address entered next to the button (for example the ERP endpoint) and reports the HTTP status."));

    private static SettingsTab BuildProcessAndRulesTab() => Tab(
        "process", "Processes and rules",
        "The process engine (workflows of the Process Builder) and the rule engine.",
        [
            Group("Process engine", "Runs processes designed in the Process Builder.",
                Toggle("ProcessEngine:RunHousekeeping", "Run process engine background work", "Timers, retries and archive. Switch on in one API instance only.", true),
                Number("ProcessEngine:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often waiting processes are looked at.", 10, 1, 3600),
                List("ProcessEngine:AllowedApiHosts", "Allowed hosts for web calls", "Process steps may only call these hosts (one per line).", SettingConsumers.Api, "erp.example.com"),
                Number("ProcessEngine:MaximumStepsPerRun", "Largest number of steps per run", "Stops runaway loops.", 500, 10, 100000),
                Number("ProcessEngine:LiveHistoryDays", "Days kept live", "Older runs move to the history database.", 30, 1, 3650),
                Number("ProcessEngine:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Rule engine", "Evaluates business rules.",
                Toggle("RuleEngine:RunHousekeeping", "Run rule engine background work", "Archive of evaluations. Switch on in one API instance only.", true),
                Number("RuleEngine:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 900, 10, 86400),
                Number("RuleEngine:LiveEvaluationDays", "Days kept live", "Older evaluations move to the history database.", 30, 1, 3650),
                Number("RuleEngine:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ]);

    private static SettingsTab BuildRetentionTab() => Tab(
        "retention", "History and archive",
        "When completed and old data moves from the production database (PDS) to the history database (ODS).",
        [
            Group("Material and stock", "Stock movements.",
                Toggle("Inventory:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Inventory:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 300, 10, 86400),
                Number("Inventory:LiveMovementDays", "Days kept live", "Older movements move to the history database.", 90, 1, 3650),
                Number("Inventory:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Production orders", "Completed orders.",
                Toggle("Production:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Production:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 3600, 10, 86400),
                Number("Production:ArchiveAfterDays", "Archive completed orders after (days)", "Completed orders older than this move to the history database.", 90, 1, 3650),
                Number("Production:ArchiveBatchSize", "Orders per step", "Orders moved in one step.", 100, 1, 10000)),
            Group("Quality", "Measurements.",
                Toggle("Quality:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Quality:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 900, 10, 86400),
                Number("Quality:LiveMeasurementDays", "Days kept live", "Older measurements move to the history database.", 180, 1, 3650),
                Number("Quality:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Maintenance", "Tool usage and generated work orders.",
                Toggle("Maintenance:RunHousekeeping", "Run maintenance background work", "Switch on in one API instance only.", true),
                Toggle("Maintenance:GenerateWorkOrders", "Generate maintenance orders automatically", "Plans create their orders when due.", true),
                Number("Maintenance:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the step runs.", 900, 10, 86400),
                Number("Maintenance:LiveToolUsageDays", "Tool usage kept live (days)", "Older usage moves to the history database.", 180, 1, 3650),
                Number("Maintenance:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ]);

    private static SettingsTab BuildStorageTab() => Tab(
        "storage", "Storage",
        "Files the MES stores: 3D models and the encryption key store.",
        [
            Group("3D models", "Uploaded model files for 3D work instructions and defect marking.",
                Number("Models3D:MaxFileMegabytes", "Largest model file (MB)", "Bigger files are refused.", 50, 1, 2000))
        ]);

    private static SettingsTab BuildPortalTab() => Tab(
        "portal", "Portal",
        "Behaviour of the browser portal for operators and managers.",
        [
            Group("Sessions", "Automatic sign-out and shop-floor mode.",
                Number("Portal:IdleTimeoutMinutes", "Sign out idle users after (minutes)", "0 = never. The user is warned before the sign-out.", 0, 0, 1440, SettingConsumers.Portal),
                Toggle("Portal:KioskMode", "Kiosk mode", "Blocks accidental browser navigation on shop-floor terminals.", false, SettingConsumers.Portal))
        ]);

    private static SettingsTab BuildMonitoringTab() => Tab(
        "monitoring", "Logging and monitoring",
        "What the applications write to their logs and where traces are sent.",
        [
            Group("Logging", "Detail of the application logs.",
                Choice("Logging:LogLevel:Default", "Log level", "Trace, Debug, Information, Warning, Error or Critical.", "Information",
                    ["Trace", "Debug", "Information", "Warning", "Error", "Critical"], SettingConsumers.All, false)),
            Group("Tracing and documentation", "Optional OpenTelemetry collector and the Swagger pages of the API.",
                Url("OpenTelemetry:OtlpEndpoint", "OpenTelemetry collector", "Traces and metrics are sent here. Empty = off.", "", SettingConsumers.Api, false, true, "http://${AppAddress}:4317"),
                Toggle("Swagger:Enabled", "Show the API documentation pages", "Off in production.", false))
        ],
        Test("collector", "Test collector", "Opens a network connection to the collector address."));

    private static SettingsTab BuildStartupTab() => Tab(
        "startup", "Start and demo data",
        "First start of the system: the administrator, the tenant and the demo data.",
        [
            Group("First start", "Used once when the database is empty.",
                Text("Seed:TenantCode", "Tenant code", "Code of the first tenant.", "DEFAULT"),
                Text("Seed:AdminUserName", "Administrator user name", "The first user.", "admin"),
                Text("Seed:AdminEmail", "Administrator e-mail", "Address of the first user.", "admin@sudarashan.local"),
                Secret("Seed:AdminPassword", "Administrator password", "Needed on the very first start: without it no administrator is created. Remove it afterwards.")),
            Group("Demo data", "Sample data for training and tests. Never on a production system.",
                Toggle("Seed:DemoData", "Load demo data", "Adds the sample product, machines and orders when the API starts.", false),
                Toggle("Seed:ResetDemoData", "Reset demo data at start", "Deletes and recreates the demo data at every start.", false))
        ]);
}
