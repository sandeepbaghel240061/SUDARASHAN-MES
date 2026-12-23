namespace MES.ProcessEngine;

/// <summary>Settings of the workflow engine (configuration section "ProcessEngine").</summary>
public sealed class ProcessEngineOptions
{
    public const string Section = "ProcessEngine";

    /// <summary>Run the workflow housekeeping (timers, triggers, escalation, archiving) in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 10;

    /// <summary>Hosts the API request activity may call. Empty: none.</summary>
    public List<string> AllowedApiHosts { get; set; } = [];

    /// <summary>Header values (for example "Bearer ...") by name, for API requests that need authorization. Keep them in user secrets or the environment, never in the process design.</summary>
    public Dictionary<string, string> ApiSecrets { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Most steps one run executes before it is stopped as a possible endless loop.</summary>
    public int MaximumStepsPerRun { get; set; } = 500;

    /// <summary>Finished instances keep their step history in the live database (PDS) this many days before it moves to the historical database (ODS).</summary>
    public int LiveHistoryDays { get; set; } = 30;

    /// <summary>Rule evaluation records stay this many days in the live database before they move to the historical database.</summary>
    public int LiveRuleEvaluationDays { get; set; } = 30;

    public int ArchiveBatchSize { get; set; } = 5000;
}
