namespace MES.Configuration;

/// <summary>
/// Every setting that this MES really reads, in the sections of the Configuration Manager page. A setting that no part of
/// the product reads is not listed here. The default is what the product uses when nothing is stored.
/// </summary>
public static class SettingCatalog
{
    public const string VariablesKeyPrefix = "Variables:";

    private static readonly Lazy<IReadOnlyList<SettingsSection>> AllSections = new(BuildSections);

    public static IReadOnlyList<SettingsSection> Sections => AllSections.Value;

    public static IEnumerable<SettingDefinition> AllSettings =>
        Sections.SelectMany(section => section.Groups).SelectMany(group => group.Settings);

    /// <summary>
    /// Named secrets that the administrator adds one by one (a token for another installation, an API token for a
    /// process step). Every key that starts with one of these prefixes is a secret.
    /// </summary>
    public static readonly IReadOnlyList<NamedSecretGroup> NamedSecretGroups =
    [
        new("Deployment:Secrets:", "Secrets for other installations",
            "Sign-in tokens of other installations, by secret name. Environments of the Global Process Manager refer to a secret by its name; the value is kept only here."),
        new("ProcessEngine:ApiSecrets:", "Secrets for web calls of processes",
            "Authorization values that API request steps of a process send, by name (for example ERP_TOKEN). A process step names the secret; the value is kept only here."),
    ];

    public static bool IsDynamicSecretKey(string key)
    {
        return NamedSecretGroups.Any(group => key.StartsWith(group.Prefix, StringComparison.OrdinalIgnoreCase) && key.Length > group.Prefix.Length);
    }

    /// <summary>True for secrets of the catalog and for named secrets: these are stored encrypted and never shown.</summary>
    public static bool IsSecretKey(string key)
    {
        return Find(key)?.IsSecret == true || IsDynamicSecretKey(key);
    }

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

    private static SettingDefinition OptionalChoice(string key, string label, string description, string[] choices,
        SettingConsumers consumers = SettingConsumers.Api)
        => new(key, label, description, SettingKind.Choice, choices[0], consumers, choices, null, null, false, true, "");

    private static SettingDefinition List(string key, string label, string description,
        SettingConsumers consumers = SettingConsumers.Api, string example = "")
        => new(key, label, description, SettingKind.List, "", consumers, [], null, null, false, true, example);

    private static SettingDefinition Directory(string key, string label, string description,
        SettingConsumers consumers = SettingConsumers.All, string example = "")
        => new(key, label, description, SettingKind.Directory, "", consumers, [], null, null, false, true, example);

    private static SettingGroup Group(string title, string description, params SettingDefinition[] settings)
        => new(title, description, settings);

    private static SettingsSection Section(string id, string title, string description, SettingGroup[] groups,
        params ConnectionTestDefinition[] tests)
        => new(id, title, description, groups, tests);

    private static ConnectionTestDefinition Test(string id, string label, string description)
        => new(id, label, description);

    // ----- the sections of the one configuration page ------------------------------------------------------------------------------------------------

    private static IReadOnlyList<SettingsSection> BuildSections()
    {
        return
        [
            BuildSystemSection(),
            BuildDatabaseSection(),
            BuildSecuritySection(),
            BuildMessagingSection(),
            BuildMachineSection(),
            BuildEdgeGatewaySection(),
            BuildAnalyticsSection(),
            BuildIntegrationSection(),
            BuildProcessAndRulesSection(),
            BuildRetentionSection(),
            BuildDeploymentSection(),
            BuildStorageSection(),
            BuildPortalSection(),
            BuildMonitoringSection(),
            BuildStartupSection(),
        ];
    }

    private static SettingsSection BuildSystemSection() => Section(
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
            Group("Where each application listens", "The address and port each application binds to. Read at start by every application; an installer's ASPNETCORE_URLS or a launch profile still wins. Empty = the application's own default. Use http://+:5101 for all network cards, http://localhost:5101 for this computer only.",
                Text("Hosting:Urls:Api", "MES API", "Addresses the API listens on, separated by semicolons.", "", SettingConsumers.Api, false, true, "http://+:5101"),
                Text("Hosting:Urls:Portal", "Portal", "Addresses the portal listens on.", "", SettingConsumers.Portal, false, true, "http://+:5100"),
                Text("Hosting:Urls:ProcessBuilder", "Process Builder", "Addresses the Process Builder listens on.", "", SettingConsumers.ProcessBuilder, false, true, "http://+:5102"),
                Text("Hosting:Urls:GlobalProcessManager", "Global Process Manager", "Addresses the Global Process Manager listens on.", "", SettingConsumers.GlobalProcessManager, false, true, "http://+:5103"),
                Text("Hosting:Urls:ConfigurationManager", "Configuration Manager", "Addresses this manager listens on. It still answers only this computer unless remote access is allowed.", "", SettingConsumers.None, false, true, "http://localhost:5104"),
                Text("Hosting:Urls:ReportingClient", "Reporting Client", "Addresses the Reporting Client (history reports from the ODS only) listens on.", "", SettingConsumers.None, false, true, "http://localhost:5106")),
            Group("Application server address",
                "The DNS name of the computer that runs the MES API and its background services.",
                Text("AllowedHosts", "Allowed host names",
                    "Host names the applications answer to. * means any. Separate several with a semicolon.", "*",
                    SettingConsumers.All, false, true, "${WebAddress};localhost"))
        ],
        Test("addresses", "Check the addresses", "Looks up the DNS name of WebAddress and AppAddress and asks the MES API whether it is running."));

    private static SettingsSection BuildDatabaseSection() => Section(
        "database", "Database connections",
        "Two databases: the production database (PDS) holds the live data; the history database (ODS) receives completed and old data for history and reports. Passwords are stored encrypted and are never shown.",
        [
            Group("Database system", "Which database product each database uses. Each product has its own migrations; the connection fields below are interpreted for the product you choose.",
                Choice("Database:Provider", "Database product of the production database", "PostgreSql, SqlServer or Oracle (Oracle 19c or newer).", "PostgreSql", ["PostgreSql", "SqlServer", "Oracle"]),
                OptionalChoice("Database:ArchiveProvider", "Database product of the history database", "Leave empty to use the same product as the production database. A different product is possible, for example Oracle for production and PostgreSQL for history.", ["", "PostgreSql", "SqlServer", "Oracle"]),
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
            Text(prefix + "Server", "Server", "Host name (SQL Server: host name\\instance; Oracle: host name of the listener).", "", SettingConsumers.Api | SettingConsumers.Portal, false, true, "${AppAddress}"),
            Number(prefix + "Port", "Port", "Leave 0 for the product default (5432 for PostgreSQL, 1433 for SQL Server, 1521 for Oracle).", 0, 0, 65535, SettingConsumers.Api | SettingConsumers.Portal),
            Text(prefix + "Database", "Database name", "The name of the database. For Oracle: the service name (for example FREEPDB1 or ORCLPDB1).", defaultDatabase, SettingConsumers.Api | SettingConsumers.Portal),
            Toggle(prefix + "IntegratedSecurity", "Use Windows sign-in (SQL Server only)", "Connect with the account that runs the service instead of a user name and password.", false, SettingConsumers.Api | SettingConsumers.Portal),
            Text(prefix + "UserName", "User name", "Database user. For Oracle this is the schema owner that holds the tables. Not used with Windows sign-in.", "", SettingConsumers.Api | SettingConsumers.Portal),
            Secret(prefix + "Password", "Password", "The password of the database user.", SettingConsumers.Api | SettingConsumers.Portal),
            Toggle(prefix + "TrustServerCertificate", "Trust the server certificate", "Accept the certificate of the database server without checking the chain (test systems only).", false, SettingConsumers.Api | SettingConsumers.Portal),
            Secret(prefix + "ConnectionStringOverride", "Complete connection string (optional)", "If you fill this in, it is used as it is and the fields above are ignored.", SettingConsumers.Api | SettingConsumers.Portal));
    }

    private static SettingsSection BuildSecuritySection() => Section(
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
                Number("Security:LoginRateLimitPerMinute", "Sign-in attempts per minute and address", "Protects against password guessing from one computer.", 20, 1, 1000),
                Toggle("Security:AllowFraming", "Allow other sites to show the pages in a frame", "Off protects against clickjacking. Switch on only when the portal must be embedded in another page.", false)),
            Group("Password policy", "More rules for passwords of users (the minimum length is above).",
                Toggle("Security:Password:RequireDigit", "Require a digit", "A password must contain 0-9.", true),
                Toggle("Security:Password:RequireUppercase", "Require an upper case letter", "A password must contain A-Z.", true),
                Toggle("Security:Password:RequireLowercase", "Require a lower case letter", "A password must contain a-z.", true),
                Toggle("Security:Password:RequireNonAlphanumeric", "Require a symbol", "A password must contain a character that is not a letter or digit.", true)),
            Group("Encrypted connections (HTTPS)", "The certificate that applications use for https addresses (an address that starts with https:// under Where each application listens). Leave empty to terminate TLS in a reverse proxy.",
                Text("Kestrel:Certificates:Default:Path", "Certificate file", "Path of the .pfx (or .pem) certificate file.", "", SettingConsumers.All, false, true, "C:\\Certificates\\mes.pfx"),
                Text("Kestrel:Certificates:Default:KeyPath", "Private key file (.pem only)", "Only for a .pem certificate.", "", SettingConsumers.All, false, true),
                Secret("Kestrel:Certificates:Default:Password", "Certificate password", "Password of the .pfx file.", SettingConsumers.All)),
            Group("Reverse proxy and request size", "When IIS, nginx or another proxy sits in front of the applications.",
                Toggle("Hosting:TrustForwardedHeaders", "Trust the proxy headers", "Take the real client address and https from X-Forwarded-* headers. Needed so that sign-in limits and audit show the user's address, not the proxy's.", false, SettingConsumers.All),
                List("Hosting:KnownProxies", "Proxy addresses", "IP addresses of the proxies to trust (one per line). Empty = only a proxy on the same computer.", SettingConsumers.All, "10.0.0.5"),
                Number("Hosting:MaxRequestBodyMegabytes", "Largest request (MB)", "Biggest upload the applications accept. 0 = the default of the web server (about 30 MB). Raise it when 3D models or import files are bigger.", 0, 0, 4096, SettingConsumers.All)),
            Group("Browser access (CORS)", "Web addresses of other sites whose browser pages may call the API. Empty = only the same site.",
                List("Cors:AllowedOrigins", "Allowed origins", "One address per line, for example https://portal.example.com.", SettingConsumers.Api, "https://portal.example.com")),
            Group("Encryption keys", "Applications keep their cookie and anti-forgery keys here so that a restart or a second copy of the application keeps working.",
                Directory("DataProtection:KeysDirectory", "Keys directory", "An empty directory path means the keys are kept in memory only. Use a protected directory on the server.", SettingConsumers.All, "D:\\MES\\keys"))
        ],
        Test("keys", "Test keys directory", "Checks that the directory exists (or can be created) and that the service account can write in it."));

    private static SettingsSection BuildMessagingSection() => Section(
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

    private static SettingsSection BuildMachineSection() => Section(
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
            Group("Machine Integrator (action groups and actions)", "The processor that runs action groups when machine values change.",
                OptionalChoice("MachineIntegration:Integrator:RunProcessor", "Run the action processor in this host", "Empty = follows the machine background work switch above. Switch on in one API instance only.", ["", "true", "false"]),
                Number("MachineIntegration:HousekeepingIntervalSeconds", "Machine background work interval (seconds)", "How often gateway watch, Andon escalation and archive run.", 30, 1, 3600),
                Number("MachineIntegration:Integrator:ProcessorIntervalSeconds", "Processor interval (seconds)", "How often the action queue is looked at.", 1, 1, 3600),
                Text("MachineIntegration:Integrator:LogDirectory", "Log folder of Log to file actions", "Relative paths start at the folder of the application.", "integrator-logs"),
                Number("MachineIntegration:Integrator:MaximumTriggerAgeSeconds", "Oldest value that triggers actions (seconds)", "A value replayed after an outage does not trigger action groups.", 60, 1, 86400),
                Number("MachineIntegration:Integrator:NonPersistentExpirySeconds", "Non-persistent actions expire after (seconds)", "A queued action that waited longer is dropped.", 300, 1, 86400),
                Number("MachineIntegration:Integrator:MaximumRunsPerRound", "Most action runs per round", "Limits the work of one processor round.", 50, 1, 10000),
                Number("MachineIntegration:Integrator:LiveExecutionDays", "Finished runs kept live (days)", "Older runs move to the history database.", 7, 1, 3650),
                Number("MachineIntegration:Integrator:ExecutionRetentionDays", "Finished runs kept without history database (days)", "Without a history database older runs are deleted.", 90, 1, 36500)),
            Group("History", "How long machine data stays in the production database before it moves to the history database.",
                Number("MachineIntegration:LiveHistoryDays", "Days kept live", "Older machine history moves to the history database.", 7, 1, 3650),
                Number("MachineIntegration:TagHistoryRetentionDays", "Tag history kept (days)", "Tag values older than this are removed from the history database.", 90, 1, 36500),
                Number("MachineIntegration:EventRetentionDays", "Events kept (days)", "Machine events older than this are removed from the history database.", 365, 1, 36500),
                Number("MachineIntegration:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ],
        Test("opcua", "Test machine endpoint", "Opens a network connection to a machine address (host:port, for example the OPC UA server) entered next to the button."));

    private static SettingsSection BuildAnalyticsSection() => Section(
        "analytics", "Analytics configuration",
        "The optional Python analytics service (forecasts, anomaly detection).",
        [
            Group("Python analytics service", "Off by default; the MES works without it.",
                Toggle("Analytics:PythonService:Enabled", "Use the Python service", "Switch on when the service is installed.", false),
                Url("Analytics:PythonService:BaseUrl", "Service address", "Where the Python service listens.", "http://localhost:5200", SettingConsumers.Api, false, true, "http://${AppAddress}:5200"),
                Secret("Analytics:PythonService:ApiKey", "Service key", "Sent to the Python service with every call. Leave empty if the service does not ask for one."),
                Number("Analytics:PythonService:TimeoutSeconds", "Timeout (seconds)", "How long the API waits for an answer.", 15, 1, 300))
        ],
        Test("analytics", "Test Python service", "Calls the address of the service and reports the answer."));

    private static SettingsSection BuildIntegrationSection() => Section(
        "integration", "Integration",
        "Messages to and from ERP, PLM and other systems: which hosts may be called and how deliveries are retried.",
        [
            Group("Outgoing deliveries", "Security rules and retry behaviour of the integration outbox.",
                List("Integration:AllowedHosts", "Allowed target hosts", "The integration may only call these hosts (one per line). Empty = no outgoing calls.", SettingConsumers.Api, "erp.example.com"),
                Toggle("Integration:AllowInsecureHttp", "Allow plain http", "Allow targets without TLS. Only for test systems.", false),
                Toggle("Integration:RunHousekeeping", "Run delivery and archive work", "Switch on in one API instance only.", true),
                Number("Integration:IntervalSeconds", "Delivery interval (seconds)", "How often the outbox is processed.", 10, 1, 3600),
                Number("Integration:DeliveryBatchSize", "Deliveries per round", "Messages sent in one round.", 50, 1, 1000),
                Number("Integration:MaximumPayloadCharacters", "Largest message (characters)", "Bigger messages are refused.", 1000000, 1000, 100000000),
                Number("Integration:MaximumAttempts", "Attempts per message", "After this many failures a message is marked failed.", 6, 1, 100),
                Number("Integration:LiveMessageDays", "Days kept live", "Older messages move to the history database.", 30, 1, 3650),
                Number("Integration:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 1000, 100, 100000))
        ],
        Test("http", "Test a web address", "Calls an address entered next to the button (for example the ERP endpoint) and reports the HTTP status."));

    private static SettingsSection BuildProcessAndRulesSection() => Section(
        "process", "Processes and rules",
        "The process engine (workflows of the Process Builder) and the rule engine.",
        [
            Group("Process engine", "Runs processes designed in the Process Builder.",
                Toggle("ProcessEngine:RunHousekeeping", "Run process engine background work", "Timers, retries and archive. Switch on in one API instance only.", true),
                Number("ProcessEngine:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often waiting processes are looked at.", 10, 1, 3600),
                List("ProcessEngine:AllowedApiHosts", "Allowed hosts for web calls", "Process steps may only call these hosts (one per line).", SettingConsumers.Api, "erp.example.com"),
                Number("ProcessEngine:MaximumStepsPerRun", "Largest number of steps per run", "Stops runaway loops.", 500, 10, 100000),
                Number("ProcessEngine:LiveHistoryDays", "Days kept live", "Older runs move to the history database.", 30, 1, 3650),
                Number("ProcessEngine:LiveRuleEvaluationDays", "Rule evaluations kept live (days)", "Older evaluations move to the history database.", 30, 1, 3650),
                Number("ProcessEngine:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Rule engine", "Evaluates business rules.",
                Toggle("RuleEngine:RunHousekeeping", "Run rule engine background work", "Archive of evaluations. Switch on in one API instance only.", true),
                Number("RuleEngine:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 900, 10, 86400),
                Number("RuleEngine:LiveEvaluationDays", "Days kept live", "Older evaluations move to the history database.", 30, 1, 3650),
                Number("RuleEngine:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ]);

    private static SettingsSection BuildRetentionSection() => Section(
        "retention", "History and archive",
        "When completed and old data moves from the production database (PDS) to the history database (ODS).",
        [
            Group("Material and stock", "Stock movements.",
                Toggle("Inventory:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Inventory:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 300, 10, 86400),
                Number("Inventory:LiveMovementDays", "Days kept live", "Older movements move to the history database.", 90, 1, 3650),
                Number("Inventory:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Production orders", "Completed orders.",
                Toggle("Production:RequireProductionLine", "Every order must have a production line", "Off for plants that do not work with lines.", true),
                Toggle("Production:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Production:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 3600, 10, 86400),
                Number("Production:ArchiveAfterDays", "Archive completed orders after (days)", "Completed orders older than this move to the history database.", 90, 1, 3650),
                Number("Production:ArchiveBatchSize", "Orders per step", "Orders moved in one step.", 100, 1, 10000)),
            Group("Quality", "Measurements.",
                Toggle("Quality:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("Quality:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 900, 10, 86400),
                Number("Quality:LiveMeasurementDays", "Days kept live", "Older measurements move to the history database.", 180, 1, 3650),
                Number("Quality:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Reason codes", "Recorded reasons (scrap, downtime, rework and so on).",
                List("ReasonCodes:RequiredContexts", "Contexts where a reason is required", "One context per line, for example ScrapReport or MachineDowntime. Where a context is not listed the reason stays optional.", SettingConsumers.Api, "ScrapReport"),
                Toggle("ReasonCodes:RunHousekeeping", "Run archive work", "Switch on in one API instance only.", true),
                Number("ReasonCodes:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the archive step runs.", 900, 10, 86400),
                Number("ReasonCodes:LiveUsageDays", "Days kept live", "Older records move to the history database.", 365, 1, 3650),
                Number("ReasonCodes:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000)),
            Group("Maintenance", "Tool usage and generated work orders.",
                Toggle("Maintenance:RunHousekeeping", "Run maintenance background work", "Switch on in one API instance only.", true),
                Toggle("Maintenance:GenerateWorkOrders", "Generate maintenance orders automatically", "Plans create their orders when due.", true),
                Number("Maintenance:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often the step runs.", 900, 10, 86400),
                Number("Maintenance:LiveToolUsageDays", "Tool usage kept live (days)", "Older usage moves to the history database.", 180, 1, 3650),
                Number("Maintenance:ArchiveBatchSize", "Archive batch size", "Rows moved in one step.", 5000, 100, 100000))
        ]);

    private static SettingsSection BuildEdgeGatewaySection() => Section(
        "edge", "Edge gateway (this computer)",
        "Only for a computer that runs an edge gateway next to machines. Open the Configuration Manager on that computer and fill this section; on the MES server it can stay empty.",
        [
            Group("Connection to the MES", "How the gateway reaches the API and proves who it is.",
                Url("EdgeGateway:ServerUrl", "MES API address", "Base address of the MES API that the gateway uploads to.", "", SettingConsumers.EdgeGateway, false, true, "https://${AppAddress}/"),
                Secret("EdgeGateway:GatewayKey", "Gateway key", "The key made when the gateway is registered in the MES (shown once there).", SettingConsumers.EdgeGateway),
                Number("EdgeGateway:HttpTimeoutSeconds", "HTTP timeout (seconds)", "How long the gateway waits for the MES.", 30, 1, 600, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:RetryDelaySeconds", "Retry delay (seconds)", "Wait between retries when the MES cannot be reached.", 10, 1, 3600, SettingConsumers.EdgeGateway)),
            Group("Machine Integrator client", "Action groups that run on this gateway (when the gateway is set to run them in the MES).",
                Text("EdgeGateway:Integrator:LogDirectory", "Log folder of Log to file actions", "Relative paths start in the data folder.", "integrator-logs", SettingConsumers.EdgeGateway),
                Number("EdgeGateway:Integrator:MaximumTriggerAgeSeconds", "Ignore older changes (seconds)", "A point change older than this (replayed after an outage) does not trigger action groups.", 60, 1, 86400, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:Integrator:NonPersistentExpirySeconds", "Drop waiting runs after (seconds)", "A queued action that is not persistent is dropped when it waited longer.", 300, 1, 86400, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:Integrator:MaximumRunsPerRound", "Most runs per round", "Action runs carried out in one round (one second).", 50, 1, 10000, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:Integrator:KeepReportedRunsDays", "Keep reported runs (days)", "Finished runs that the MES confirmed are deleted from the local database after this time.", 7, 1, 3650, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:Integrator:MaximumReportsPerUpload", "Most run reports per upload", "Finished runs sent to the MES with one upload.", 200, 1, 10000, SettingConsumers.EdgeGateway)),
            Group("Local data", "The offline buffer and simulation.",
                Directory("EdgeGateway:DataDirectory", "Data folder", "Folder for the offline buffer and the cached configuration.", SettingConsumers.EdgeGateway, "D:\\MES\\edge-data"),
                Number("EdgeGateway:MaximumBufferedSamples", "Largest buffer (samples)", "While the MES is unreachable the oldest samples are dropped first.", 2000000, 1000, 1000000000, SettingConsumers.EdgeGateway),
                Number("EdgeGateway:RefreshUnchangedValuesSeconds", "Resend unchanged values every (seconds)", "So that the MES knows a value is current.", 300, 1, 86400, SettingConsumers.EdgeGateway),
                Toggle("EdgeGateway:AllowSimulation", "Allow simulated machines", "Only on development and test computers; the MES must allow it too.", false, SettingConsumers.EdgeGateway))
        ],
        Test("gateway", "Test connection to the MES", "Calls the MES API address entered above."));

    private static SettingsSection BuildDeploymentSection() => Section(
        "deployment", "Global Process Manager (sites)",
        "This installation as a site of the Global Process Manager: its name, the health checks of registered services and the secrets for other installations.",
        [
            Group("This site", "How this installation presents itself when it sends or receives packages.",
                Text("Deployment:SiteCode", "Site code", "Code of this installation's own environment; the source site of packages made here.", "MAIN"),
                Text("Deployment:SiteName", "Site name", "Name shown for this installation.", "This system"),
                Number("Deployment:MaximumPackageMegabytes", "Largest package (MB)", "Bigger package files are refused.", 20, 1, 1000)),
            Group("Background work", "Scheduled deployments and service health checks.",
                Toggle("Deployment:RunHousekeeping", "Run deployment background work", "Scheduled deployments and reports to the primary site. Switch on in one API instance only.", true),
                Number("Deployment:HousekeepingIntervalSeconds", "Check interval (seconds)", "How often scheduled deployments are looked at.", 30, 1, 3600),
                Number("Deployment:ServiceCheckIntervalSeconds", "Service health check interval (seconds)", "How often the hub checks each registered service.", 60, 5, 3600),
                Number("Deployment:ServiceFailuresBeforeDown", "Failed checks before a service counts as down", "Fewer failures count as degraded.", 2, 1, 100),
                Number("Deployment:NotificationRetentionDays", "Undelivered notifications kept (days)", "Then they are dropped.", 6, 1, 365))
        ]);

    private static SettingsSection BuildStorageSection() => Section(
        "storage", "Storage",
        "Files the MES stores: 3D models and the encryption key store.",
        [
            Group("Excel and CSV import", "Limits of file import in every list screen and in the organization workbook.",
                Number("Spreadsheets:MaximumImportRows", "Most rows in one import", "A bigger file is refused (import it in parts).", 5000, 1, 1000000, SettingConsumers.Api | SettingConsumers.Portal),
                Number("Spreadsheets:MaximumFileMegabytes", "Largest import file (MB)", "A bigger file is refused.", 10, 1, 500, SettingConsumers.Api | SettingConsumers.Portal)),
            Group("Reports", "Row limits of the report builder.",
                Number("Reporting:DefaultRows", "Rows shown by default", "Number of rows a new report asks for.", 5000, 1, 1000000, SettingConsumers.Api | SettingConsumers.Portal),
                Number("Reporting:MaximumRows", "Most rows a report can read", "A report stops reading at this number and says that it was cut.", 20000, 100, 10000000, SettingConsumers.Api | SettingConsumers.Portal),
                Toggle("Reporting:RunScheduledDelivery", "Send scheduled reports by e-mail", "Switch on in one API instance only. Needs the mail server of the Notification settings.", true),
                Number("Reporting:CheckIntervalSeconds", "Check interval for scheduled reports (seconds)", "How often the system looks for reports whose time has come.", 60, 10, 3600)),
            Group("3D models", "Uploaded model files for 3D work instructions and defect marking.",
                Number("Models3D:MaxFileMegabytes", "Largest model file (MB)", "Bigger files are refused.", 50, 1, 2000))
        ]);

    private static SettingsSection BuildPortalSection() => Section(
        "portal", "Portal",
        "Behaviour of the browser portal for operators and managers.",
        [
            Group("Sessions", "Automatic sign-out and shop-floor mode.",
                Number("Portal:IdleTimeoutMinutes", "Sign out idle users after (minutes)", "0 = never. The user is warned before the sign-out.", 0, 0, 1440, SettingConsumers.Portal),
                Number("Portal:SessionHours", "Sign-in lasts (hours)", "How long a portal sign-in stays valid, even if the user keeps working.", 10, 1, 720, SettingConsumers.Portal),
                Choice("Portal:CookieSecure", "Sign-in cookie security", "SameAsRequest sends the cookie over http or https as the page was opened. Always demands https; use it when a reverse proxy ends TLS.", "SameAsRequest", ["SameAsRequest", "Always", "None"], SettingConsumers.Portal),
                Toggle("Portal:KioskMode", "Kiosk mode", "Blocks accidental browser navigation on shop-floor terminals.", false, SettingConsumers.Portal))
        ]);

    private static SettingsSection BuildMonitoringSection() => Section(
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

    private static SettingsSection BuildStartupSection() => Section(
        "startup", "Start and demo data",
        "First start of the system: the administrator, the tenant and the demo data.",
        [
            Group("First start", "Used once when the database is empty.",
                Text("Seed:TenantCode", "Tenant code", "Code of the first tenant.", "DEFAULT"),
                Text("Seed:TenantName", "Tenant name", "Name of the first tenant.", "Default tenant"),
                Text("Seed:AdminUserName", "Administrator user name", "The first user.", "admin"),
                Text("Seed:AdminEmail", "Administrator e-mail", "Address of the first user.", "admin@sudarashan.local"),
                Secret("Seed:AdminPassword", "Administrator password", "Needed on the very first start: without it no administrator is created. Remove it afterwards.")),
            Group("Demo data", "Sample data for training and tests. Never on a production system.",
                Toggle("Seed:DemoData", "Load demo data", "Adds the sample product, machines and orders when the API starts.", false),
                Toggle("Seed:ResetDemoData", "Reset demo data at start", "Deletes and recreates the demo data at every start.", false))
        ]);
}
