namespace MES.Integration;

/// <summary>Settings of the integration module (configuration section "Integration").</summary>
public sealed class IntegrationOptions
{
    public const string Section = "Integration";

    /// <summary>Run the sender and the housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    /// <summary>Seconds between two rounds of the sender and the housekeeping.</summary>
    public int IntervalSeconds { get; set; } = 10;

    /// <summary>Outbound messages delivered per tenant and round.</summary>
    public int DeliveryBatchSize { get; set; } = 50;

    /// <summary>Delivery attempts before an outbound message becomes a dead letter.</summary>
    public int MaximumAttempts { get; set; } = 6;

    /// <summary>
    /// Messages stay this many days in the live database (PDS) after they are finished, then move to the historical
    /// database (ODS).
    /// </summary>
    public int LiveMessageDays { get; set; } = 30;

    public int ArchiveBatchSize { get; set; } = 1000;

    /// <summary>
    /// Host names the MES may call. Empty = any host. Set it in production, so a changed connection cannot make the
    /// server call an address that was not approved.
    /// </summary>
    public string[] AllowedHosts { get; set; } = [];

    /// <summary>Allow plain http:// connections. Off by default; use it for tests on a closed network only.</summary>
    public bool AllowInsecureHttp { get; set; }

    /// <summary>Largest inbound document accepted, in characters.</summary>
    public int MaximumPayloadCharacters { get; set; } = 1_000_000;
}
