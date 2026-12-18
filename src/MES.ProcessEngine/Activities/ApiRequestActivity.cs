using System.Net;
using System.Text;
using MES.Domain.ProcessEngine;
using MES.Domain.ProcessEngine.Expressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MES.ProcessEngine.Activities;

/// <summary>
/// Calls an HTTP API. Only hosts listed in the setting <c>ProcessEngine:AllowedApiHosts</c> can be called (an
/// empty list allows none), so a process design cannot be used to reach internal services. Responses are limited
/// in size and time.
/// </summary>
internal sealed class ApiRequestActivity : IProcessActivity
{
    public const string HttpClientName = "process-engine-api";
    private const int MaximumResponseCharacters = 20000;

    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.ApiRequest,
        "API request",
        ActivityCategories.Data,
        "Calls an HTTP API of an allowed host and stores the status code and body in variables (apiResponse.status, apiResponse.body). Simulations call nothing and use the value the tester gives as the body.",
        "cloud",
        [
            new ActivitySettingInfo("method", "Method", ActivitySettingKind.Choice, true, null, ["GET", "POST", "PUT"], "GET"),
            new ActivitySettingInfo("url", "URL", ActivitySettingKind.Template, true, "For example: https://erp.example.com/orders/{{orderNumber}}"),
            new ActivitySettingInfo("bodyTemplate", "Body (JSON)", ActivitySettingKind.Template),
            new ActivitySettingInfo("authorizationHeader", "Authorization header name of a secret", ActivitySettingKind.Text, false, "Name of a configured connector secret; secrets are never stored in the process"),
            new ActivitySettingInfo("timeoutSeconds", "Timeout (seconds)", ActivitySettingKind.Number, false, "Default 15, at most 60", DefaultValue: "15"),
        ],
        ["ok", "failed"]);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        if (node.Setting("url") is { } url && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.Contains("{{", StringComparison.Ordinal))
        {
            yield return "The URL must start with http:// or https://.";
        }
    }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var url = context.RenderSetting("url");
        if (context.IsSimulation)
        {
            context.SetVariable("apiResponse.body", context.SimulatedValue() ?? "{}");
            context.SetVariable("apiResponse.status", 200m);
            return ActivityResult.Next("ok", $"simulation: would call {context.Setting("method")} {url}");
        }
        var options = context.Services.GetRequiredService<IOptions<ProcessEngineOptions>>().Value;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            return ActivityResult.Fail($"'{url}' is not a valid http(s) address.");
        }
        if (!options.AllowedApiHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
        {
            return ActivityResult.Fail($"Host '{uri.Host}' is not in the list of allowed API hosts (ProcessEngine:AllowedApiHosts).");
        }
        var method = new HttpMethod(context.Setting("method") ?? "GET");
        using var request = new HttpRequestMessage(method, uri);
        if (method != HttpMethod.Get && context.Setting("bodyTemplate") is { } bodyTemplate)
        {
            request.Content = new StringContent(context.Render(bodyTemplate), Encoding.UTF8, "application/json");
        }
        if (context.Setting("authorizationHeader") is { } secretName)
        {
            if (!options.ApiSecrets.TryGetValue(secretName, out var headerValue))
            {
                return ActivityResult.Fail($"Secret '{secretName}' is not configured (ProcessEngine:ApiSecrets).");
            }
            request.Headers.TryAddWithoutValidation("Authorization", headerValue);
        }
        var timeoutSeconds = (double)Math.Clamp(context.NumberSetting("timeoutSeconds") ?? 15, 1, 60);
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        var httpClient = context.Services.GetRequiredService<IHttpClientFactory>().CreateClient(HttpClientName);
        try
        {
            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutSource.Token);
            if (body.Length > MaximumResponseCharacters)
            {
                body = body[..MaximumResponseCharacters];
            }
            context.SetVariable("apiResponse.status", (decimal)(int)response.StatusCode);
            context.SetVariable("apiResponse.body", body);
            return response.IsSuccessStatusCode
                ? ActivityResult.Next("ok", $"{(int)response.StatusCode} {response.StatusCode} from {uri.Host}")
                : ActivityResult.Fail($"{uri.Host} answered {(int)response.StatusCode} {response.StatusCode}.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ActivityResult.Fail($"{uri.Host} did not answer within {timeoutSeconds:0} seconds.");
        }
        catch (HttpRequestException exception)
        {
            return ActivityResult.Fail($"{uri.Host} could not be reached: {exception.Message}");
        }
    }
}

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
