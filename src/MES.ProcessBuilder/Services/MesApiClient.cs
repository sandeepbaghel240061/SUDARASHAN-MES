using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine;
using MES.RuleEngine;

namespace MES.ProcessBuilder.Services;

/// <summary>The MES API refused a request or could not be reached. The message is meant for the user.</summary>
public sealed class MesApiException(string message, HttpStatusCode? statusCode = null) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}

internal sealed record SignInRequestBody(string UserName, string Password, string? MfaCode);

internal sealed record TokenResponseBody(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    bool MustChangePassword);

internal sealed record ValidateGraphRequestBody(string GraphJson);

/// <summary>
/// Calls the MES API on behalf of the signed-in user. Every Process Builder feature goes through here, so the
/// builder has exactly the permissions of the user and nothing more.
/// </summary>
public sealed class MesApiClient(IHttpClientFactory httpClientFactory, BuilderSession session)
{
    public const string HttpClientName = "MesApi";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    // ---- sign-in --------------------------------------------------------------------------------

    public async Task SignInAsync(string userName, string password, string? mfaCode, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "api/v1/auth/login",
            new SignInRequestBody(userName, password, string.IsNullOrWhiteSpace(mfaCode) ? null : mfaCode.Trim()),
            requiresSignIn: false,
            cancellationToken);
        var tokens = await ReadAsync<TokenResponseBody>(response, cancellationToken);
        await session.SignInAsync(userName, tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAtUtc);
    }

    // ---- designer -------------------------------------------------------------------------------

    public Task<List<ActivityDescriptorDto>> ActivitiesAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<ActivityDescriptorDto>>("processes/activities", cancellationToken);

    public Task<List<ExpressionFunctionDto>> FunctionsAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<ExpressionFunctionDto>>("processes/functions", cancellationToken);

    public Task<ExpressionCheckDto> CheckExpressionAsync(string expression, CancellationToken cancellationToken = default)
        => SendAsync<ExpressionCheckDto>(HttpMethod.Post, "processes/expressions/check", new ExpressionCheckRequest(expression), cancellationToken);

    public Task<ValidationResultDto> ValidateGraphAsync(string graphJson, CancellationToken cancellationToken = default)
        => SendAsync<ValidationResultDto>(HttpMethod.Post, "processes/validate", new ValidateGraphRequestBody(graphJson), cancellationToken);

    public Task<SimulationResultDto> SimulateAsync(SimulateRequest request, CancellationToken cancellationToken = default)
        => SendAsync<SimulationResultDto>(HttpMethod.Post, "processes/simulate", request, cancellationToken);

    // ---- custom items: tables, functions, operations, forms -----------------------------------------

    public Task<List<MES.ProcessEngine.Custom.CustomOperationInfoDto>> CustomOperationsAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<MES.ProcessEngine.Custom.CustomOperationInfoDto>>("custom/operations", cancellationToken);

    public Task<List<MES.ProcessEngine.Custom.CustomItemSummaryDto>> CustomItemsAsync(MES.Domain.Custom.CustomKind? kind, CancellationToken cancellationToken = default)
        => GetAsync<List<MES.ProcessEngine.Custom.CustomItemSummaryDto>>(kind is { } wanted ? $"custom/items?kind={wanted}" : "custom/items", cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> CustomItemAsync(MES.Domain.Custom.CustomKind kind, string code, CancellationToken cancellationToken = default)
        => GetAsync<MES.ProcessEngine.Custom.CustomItemDto>($"custom/items/{kind}/{Uri.EscapeDataString(code)}", cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> SaveCustomItemAsync(MES.Domain.Custom.CustomKind kind, string code, MES.ProcessEngine.Custom.SaveCustomItemRequest request, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Put, $"custom/items/{kind}/{Uri.EscapeDataString(code)}", request, cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> PublishCustomItemAsync(MES.Domain.Custom.CustomKind kind, string code, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Post, $"custom/items/{kind}/{Uri.EscapeDataString(code)}/publish", null, cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> DiscardCustomDraftAsync(MES.Domain.Custom.CustomKind kind, string code, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Post, $"custom/items/{kind}/{Uri.EscapeDataString(code)}/discard-draft", null, cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> SetCustomItemActiveAsync(MES.Domain.Custom.CustomKind kind, string code, bool isActive, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Post, $"custom/items/{kind}/{Uri.EscapeDataString(code)}/active", new { Active = isActive }, cancellationToken);

    public async Task DeleteCustomItemAsync(MES.Domain.Custom.CustomKind kind, string code, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Delete, $"api/v1/custom/items/{kind}/{Uri.EscapeDataString(code)}", null, requiresSignIn: true, cancellationToken);
    }

    public Task<MES.ProcessEngine.Custom.TestFunctionResultDto> TestFunctionAsync(MES.ProcessEngine.Custom.TestFunctionRequest request, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.TestFunctionResultDto>(HttpMethod.Post, "custom/functions/test", request, cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomRowPageDto> CustomRowsAsync(string tableCode, int skip, int take, CancellationToken cancellationToken = default)
        => GetAsync<MES.ProcessEngine.Custom.CustomRowPageDto>($"custom/tables/{Uri.EscapeDataString(tableCode)}/rows?skip={skip}&take={take}", cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomRowDto> AddCustomRowAsync(string tableCode, Dictionary<string, string?> values, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomRowDto>(HttpMethod.Post, $"custom/tables/{Uri.EscapeDataString(tableCode)}/rows", new MES.ProcessEngine.Custom.CustomRowValuesRequest(values), cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomRowDto> UpdateCustomRowAsync(string tableCode, Guid rowId, Dictionary<string, string?> values, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomRowDto>(HttpMethod.Put, $"custom/tables/{Uri.EscapeDataString(tableCode)}/rows/{rowId}", new MES.ProcessEngine.Custom.CustomRowValuesRequest(values), cancellationToken);

    public async Task DeleteCustomRowAsync(string tableCode, Guid rowId, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Delete, $"api/v1/custom/tables/{Uri.EscapeDataString(tableCode)}/rows/{rowId}", null, requiresSignIn: true, cancellationToken);
    }

    public Task<MES.ProcessEngine.Custom.ArchiveRowsResultDto> ArchiveCustomRowsAsync(string tableCode, int olderThanDays, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.ArchiveRowsResultDto>(HttpMethod.Post, $"custom/tables/{Uri.EscapeDataString(tableCode)}/archive", new MES.ProcessEngine.Custom.ArchiveRowsRequest(olderThanDays), cancellationToken);

    public Task<List<MES.ProcessEngine.Custom.ArchivedRowDto>> ArchivedCustomRowsAsync(string tableCode, int skip, int take, CancellationToken cancellationToken = default)
        => GetAsync<List<MES.ProcessEngine.Custom.ArchivedRowDto>>($"custom/tables/{Uri.EscapeDataString(tableCode)}/archived-rows?skip={skip}&take={take}", cancellationToken);

    // ---- projects (solutions) ----

    public Task<List<MES.ProcessEngine.Custom.Projects.ProjectTemplateDto>> ProjectTemplatesAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<MES.ProcessEngine.Custom.Projects.ProjectTemplateDto>>("custom/projects/templates", cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> CreateProjectAsync(MES.ProcessEngine.Custom.Projects.CreateProjectRequest request, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Post, "custom/projects", request, cancellationToken);

    public Task<MES.ProcessEngine.Custom.CustomItemDto> CopyProjectAsync(string projectCode, MES.ProcessEngine.Custom.Projects.CopyProjectRequest request, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.CustomItemDto>(HttpMethod.Post, $"custom/projects/{Uri.EscapeDataString(projectCode)}/copy", request, cancellationToken);

    public Task<MES.ProcessEngine.Custom.Projects.ProjectExplorerDto> ProjectExplorerAsync(string projectCode, CancellationToken cancellationToken = default)
        => GetAsync<MES.ProcessEngine.Custom.Projects.ProjectExplorerDto>($"custom/projects/{Uri.EscapeDataString(projectCode)}/explorer", cancellationToken);

    public Task<List<MES.ProcessEngine.Custom.Projects.ProjectEnablementDto>> SetProjectEnabledAsync(string projectCode, Guid? plantId, bool enabled, CancellationToken cancellationToken = default)
        => SendAsync<List<MES.ProcessEngine.Custom.Projects.ProjectEnablementDto>>(HttpMethod.Post, $"custom/projects/{Uri.EscapeDataString(projectCode)}/enabled", new MES.ProcessEngine.Custom.Projects.SetProjectEnabledRequest(plantId, enabled), cancellationToken);

    public async Task<string> ExportProjectAsync(string projectCode, CancellationToken cancellationToken = default)
    {
        var package = await GetAsync<System.Text.Json.JsonElement>($"custom/projects/{Uri.EscapeDataString(projectCode)}/package", cancellationToken);
        return package.GetRawText();
    }

    public async Task<MES.ProcessEngine.Custom.Projects.ImportProjectResultDto> ImportProjectAsync(string packageJson, CancellationToken cancellationToken = default)
    {
        var package = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(packageJson);
        return await SendAsync<MES.ProcessEngine.Custom.Projects.ImportProjectResultDto>(HttpMethod.Post, "custom/projects/import", new { package }, cancellationToken);
    }

    public Task<MES.ProcessEngine.Custom.SubmitFormResultDto> SubmitCustomFormAsync(string formCode, Dictionary<string, string?> values, CancellationToken cancellationToken = default)
        => SendAsync<MES.ProcessEngine.Custom.SubmitFormResultDto>(HttpMethod.Post, $"custom/forms/{Uri.EscapeDataString(formCode)}/submit", new MES.ProcessEngine.Custom.SubmitFormRequest(values), cancellationToken);

    // ---- library: tests, search, where used, packages, documentation ------------------------------

    public Task<ProcessTestRunDto> RunTestsAsync(string graphJson, CancellationToken cancellationToken = default)
        => SendAsync<ProcessTestRunDto>(HttpMethod.Post, "processes/tests/run", new RunTestsRequest(graphJson), cancellationToken);

    public Task<List<ProcessSearchHitDto>> SearchProcessesAsync(string text, bool includeHistory, CancellationToken cancellationToken = default)
        => GetAsync<List<ProcessSearchHitDto>>(
            $"processes/search?text={Uri.EscapeDataString(text)}&includeHistory={includeHistory.ToString().ToLowerInvariant()}",
            cancellationToken);

    public Task<ProcessWhereUsedDto> WhereUsedAsync(string processCode, CancellationToken cancellationToken = default)
        => GetAsync<ProcessWhereUsedDto>($"processes/definitions/{Uri.EscapeDataString(processCode)}/where-used", cancellationToken);

    public Task<ProcessPackageDto> ExportPackageAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var path = $"processes/definitions/{Uri.EscapeDataString(processCode)}/package";
        return GetAsync<ProcessPackageDto>(versionNumber is { } number ? $"{path}?version={number}" : path, cancellationToken);
    }

    public Task<ImportPackageResultDto> ImportPackageAsync(ImportPackageRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ImportPackageResultDto>(HttpMethod.Post, "processes/packages/import", request, cancellationToken);

    /// <summary>The Markdown documentation of a design.</summary>
    public async Task<string> DocumentationAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var path = $"api/v1/processes/definitions/{Uri.EscapeDataString(processCode)}/documentation";
        using var response = await SendAsync(HttpMethod.Get, versionNumber is { } number ? $"{path}?version={number}" : path, null, requiresSignIn: true, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>Writes a package as JSON in the same layout the import reads.</summary>
    public static string PackageToJson(ProcessPackageDto package)
        => JsonSerializer.Serialize(package, new JsonSerializerOptions(JsonOptions) { WriteIndented = true });

    public static ProcessPackageDto? PackageFromJson(string json)
        => JsonSerializer.Deserialize<ProcessPackageDto>(json, JsonOptions);

    public Task<List<ProcessDefinitionDto>> DefinitionsAsync(string? search, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = $"processes/definitions?includeInactive={includeInactive.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            query += $"&search={Uri.EscapeDataString(search)}";
        }
        return GetAsync<List<ProcessDefinitionDto>>(query, cancellationToken);
    }

    public Task<ProcessDefinitionDto> DefinitionAsync(string processCode, CancellationToken cancellationToken = default)
        => GetAsync<ProcessDefinitionDto>($"processes/definitions/{Uri.EscapeDataString(processCode)}", cancellationToken);

    public Task<ProcessDefinitionDto> CreateProcessAsync(CreateProcessRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Post, "processes/definitions", request, cancellationToken);

    public Task<ProcessDefinitionDto> UpdateProcessAsync(string processCode, UpdateProcessRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Put, $"processes/definitions/{Uri.EscapeDataString(processCode)}", request, cancellationToken);

    public Task<ProcessGraphDto> GraphAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var path = $"processes/definitions/{Uri.EscapeDataString(processCode)}/graph";
        if (versionNumber is not null)
        {
            path += $"?version={versionNumber}";
        }
        return GetAsync<ProcessGraphDto>(path, cancellationToken);
    }

    public Task<ProcessGraphDto> SaveGraphAsync(string processCode, SaveGraphRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessGraphDto>(HttpMethod.Put, $"processes/definitions/{Uri.EscapeDataString(processCode)}/graph", request, cancellationToken);

    public Task<ValidationResultDto> ValidateVersionAsync(string processCode, int? versionNumber, CancellationToken cancellationToken = default)
    {
        var path = $"processes/definitions/{Uri.EscapeDataString(processCode)}/validation";
        if (versionNumber is not null)
        {
            path += $"?version={versionNumber}";
        }
        return GetAsync<ValidationResultDto>(path, cancellationToken);
    }

    public Task<ProcessDefinitionDto> CreateDraftAsync(string processCode, CreateDraftRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Post, $"processes/definitions/{Uri.EscapeDataString(processCode)}/draft", request, cancellationToken);

    public Task<ProcessDefinitionDto> DiscardDraftAsync(string processCode, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Delete, $"processes/definitions/{Uri.EscapeDataString(processCode)}/draft", null, cancellationToken);

    public Task<ProcessDefinitionDto> ReleaseAsync(string processCode, int versionNumber, ReleaseRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Post, $"processes/definitions/{Uri.EscapeDataString(processCode)}/versions/{versionNumber}/release", request, cancellationToken);

    public Task<ProcessDefinitionDto> RollbackAsync(string processCode, int versionNumber, RollbackRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Post, $"processes/definitions/{Uri.EscapeDataString(processCode)}/versions/{versionNumber}/rollback", request, cancellationToken);

    public Task<ProcessDefinitionDto> RetireAsync(string processCode, int versionNumber, CancellationToken cancellationToken = default)
        => SendAsync<ProcessDefinitionDto>(HttpMethod.Post, $"processes/definitions/{Uri.EscapeDataString(processCode)}/versions/{versionNumber}/retire", null, cancellationToken);

    public Task<List<ProcessTriggerDto>> TriggersAsync(string processCode, CancellationToken cancellationToken = default)
        => GetAsync<List<ProcessTriggerDto>>($"processes/definitions/{Uri.EscapeDataString(processCode)}/triggers", cancellationToken);

    public Task<ProcessTriggerDto> AddTriggerAsync(string processCode, TriggerRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessTriggerDto>(HttpMethod.Post, $"processes/definitions/{Uri.EscapeDataString(processCode)}/triggers", request, cancellationToken);

    public Task<ProcessTriggerDto> SetTriggerActiveAsync(Guid triggerId, bool isActive, CancellationToken cancellationToken = default)
        => SendAsync<ProcessTriggerDto>(HttpMethod.Post, $"processes/triggers/{triggerId}/active", new { Active = isActive }, cancellationToken);

    // ---- runtime --------------------------------------------------------------------------------

    public Task<ProcessInstanceDto> StartProcessAsync(StartProcessRequest request, CancellationToken cancellationToken = default)
        => SendAsync<ProcessInstanceDto>(HttpMethod.Post, "processes/instances", request, cancellationToken);

    public Task<List<ProcessInstanceDto>> InstancesAsync(string? processCode, ProcessInstanceStatus? status, int take, CancellationToken cancellationToken = default)
    {
        var path = $"processes/instances?take={take}";
        if (!string.IsNullOrWhiteSpace(processCode))
        {
            path += $"&processCode={Uri.EscapeDataString(processCode)}";
        }
        if (status is not null)
        {
            path += $"&status={status}";
        }
        return GetAsync<List<ProcessInstanceDto>>(path, cancellationToken);
    }

    public Task<ProcessInstanceDetailDto> InstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
        => GetAsync<ProcessInstanceDetailDto>($"processes/instances/{instanceId}", cancellationToken);

    public Task<ProcessInstanceDto> CancelInstanceAsync(Guid instanceId, string reason, CancellationToken cancellationToken = default)
        => SendAsync<ProcessInstanceDto>(HttpMethod.Post, $"processes/instances/{instanceId}/cancel", new CancelInstanceRequest(reason), cancellationToken);

    public Task<ProcessInstanceDto> SuspendInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
        => SendAsync<ProcessInstanceDto>(HttpMethod.Post, $"processes/instances/{instanceId}/suspend", null, cancellationToken);

    public Task<ProcessInstanceDto> ResumeInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
        => SendAsync<ProcessInstanceDto>(HttpMethod.Post, $"processes/instances/{instanceId}/resume", null, cancellationToken);

    public Task<List<ProcessTaskDto>> TasksAsync(bool mineOnly, int take, CancellationToken cancellationToken = default)
        => GetAsync<List<ProcessTaskDto>>($"processes/tasks?mineOnly={mineOnly.ToString().ToLowerInvariant()}&status=Open&take={take}", cancellationToken);

    public Task<ProcessTaskDto> DecideTaskAsync(Guid taskId, bool approve, string? comment, CancellationToken cancellationToken = default)
        => SendAsync<ProcessTaskDto>(HttpMethod.Post, $"processes/tasks/{taskId}/decision", new DecideTaskRequest(approve, comment), cancellationToken);

    public Task<ProcessTaskDto> SubmitTaskInputAsync(Guid taskId, string value, string? comment, CancellationToken cancellationToken = default)
        => SendAsync<ProcessTaskDto>(HttpMethod.Post, $"processes/tasks/{taskId}/input", new SubmitInputRequest(value, comment), cancellationToken);

    public Task<ProcessDashboardDto> DashboardAsync(CancellationToken cancellationToken = default)
        => GetAsync<ProcessDashboardDto>("processes/dashboard", cancellationToken);

    // ---- business rules -------------------------------------------------------------------------

    public Task<List<TriggerPointDto>> TriggerPointsAsync(CancellationToken cancellationToken = default)
        => GetAsync<List<TriggerPointDto>>("rules/trigger-points", cancellationToken);

    public Task<List<BusinessRuleDto>> RulesAsync(string? triggerPoint, CancellationToken cancellationToken = default)
    {
        var path = "rules";
        if (!string.IsNullOrWhiteSpace(triggerPoint))
        {
            path += $"?triggerPoint={Uri.EscapeDataString(triggerPoint)}";
        }
        return GetAsync<List<BusinessRuleDto>>(path, cancellationToken);
    }

    public Task<BusinessRuleDto> CreateRuleAsync(RuleRequest request, CancellationToken cancellationToken = default)
        => SendAsync<BusinessRuleDto>(HttpMethod.Post, "rules", request, cancellationToken);

    public Task<BusinessRuleDto> UpdateRuleAsync(string code, RuleRequest request, CancellationToken cancellationToken = default)
        => SendAsync<BusinessRuleDto>(HttpMethod.Put, $"rules/{Uri.EscapeDataString(code)}", request, cancellationToken);

    public Task<BusinessRuleDto> ActivateRuleAsync(string code, CancellationToken cancellationToken = default)
        => SendAsync<BusinessRuleDto>(HttpMethod.Post, $"rules/{Uri.EscapeDataString(code)}/activate", null, cancellationToken);

    public Task<BusinessRuleDto> DeactivateRuleAsync(string code, CancellationToken cancellationToken = default)
        => SendAsync<BusinessRuleDto>(HttpMethod.Post, $"rules/{Uri.EscapeDataString(code)}/deactivate", null, cancellationToken);

    public Task<RuleTestResultDto> TestRuleAsync(RuleTestRequest request, CancellationToken cancellationToken = default)
        => SendAsync<RuleTestResultDto>(HttpMethod.Post, "rules/test", request, cancellationToken);

    public Task<List<RuleEvaluationDto>> RuleEvaluationsAsync(string? ruleCode, int take, CancellationToken cancellationToken = default)
    {
        var path = $"rules/evaluations?take={take}";
        if (!string.IsNullOrWhiteSpace(ruleCode))
        {
            path += $"&ruleCode={Uri.EscapeDataString(ruleCode)}";
        }
        return GetAsync<List<RuleEvaluationDto>>(path, cancellationToken);
    }

    // ---- plumbing -------------------------------------------------------------------------------

    private Task<TResult> GetAsync<TResult>(string path, CancellationToken cancellationToken)
        => SendAsync<TResult>(HttpMethod.Get, path, null, cancellationToken);

    private async Task<TResult> SendAsync<TResult>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        var response = await SendAsync(method, "api/v1/" + path, body, requiresSignIn: true, cancellationToken);
        return await ReadAsync<TResult>(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        bool requiresSignIn,
        CancellationToken cancellationToken)
    {
        if (requiresSignIn && !session.IsSignedIn)
        {
            throw new MesApiException("Sign in first.", HttpStatusCode.Unauthorized);
        }
        var response = await SendOnceAsync(method, path, body, requiresSignIn, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && requiresSignIn && await TryRefreshAsync(cancellationToken))
        {
            response.Dispose();
            response = await SendOnceAsync(method, path, body, requiresSignIn, cancellationToken);
        }
        if (!response.IsSuccessStatusCode)
        {
            var message = await ProblemMessageAsync(response, cancellationToken);
            var statusCode = response.StatusCode;
            response.Dispose();
            throw new MesApiException(message, statusCode);
        }
        return response;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string path,
        object? body,
        bool requiresSignIn,
        CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(method, path);
        if (requiresSignIn)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        }
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }
        try
        {
            return await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new MesApiException($"The MES API could not be reached ({exception.Message}). Check MesApi:BaseUrl.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MesApiException("The MES API did not answer in time.");
        }
    }

    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(session.RefreshToken))
        {
            return false;
        }
        try
        {
            using var response = await SendOnceAsync(
                HttpMethod.Post,
                "api/v1/auth/refresh",
                new { RefreshToken = session.RefreshToken },
                requiresSignIn: false,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                await session.SignOutAsync();
                return false;
            }
            var tokens = await ReadAsync<TokenResponseBody>(response, cancellationToken);
            await session.UpdateTokensAsync(tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAtUtc);
            return true;
        }
        catch (MesApiException)
        {
            return false;
        }
    }

    private static async Task<TResult> ReadAsync<TResult>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using (response)
        {
            var result = await response.Content.ReadFromJsonAsync<TResult>(JsonOptions, cancellationToken);
            return result ?? throw new MesApiException("The MES API returned an empty answer.");
        }
    }

    private static async Task<string> ProblemMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0)
                    {
                        return field.Value[0].GetString() ?? "The request is not valid.";
                    }
                }
            }
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }
            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Not a problem document: fall through to the status text.
        }
        return response.StatusCode switch
        {
            HttpStatusCode.Forbidden => "You do not have permission for this.",
            HttpStatusCode.Unauthorized => "Your session has ended. Sign in again.",
            HttpStatusCode.NotFound => "Not found.",
            _ => $"The MES API answered {(int)response.StatusCode} {response.ReasonPhrase}.",
        };
    }
}
