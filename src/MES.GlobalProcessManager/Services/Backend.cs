using MudBlazor;

namespace MES.GlobalProcessManager.Services;

/// <summary>
/// Runs service calls from the pages and shows failures as messages. The services behind it talk to the MES API,
/// which checks every permission again, so the user can do exactly what the roles allow.
/// </summary>
public sealed class Backend(IServiceProvider services, ISnackbar snackbar, ILogger<Backend> logger)
{
    /// <summary>Runs a call and reports failures to the user. Returns (false, default) when it failed.</summary>
    public async Task<(bool Ok, TResult? Result)> TryAsync<TService, TResult>(
        Func<TService, Task<TResult>> call,
        string? successMessage = null) where TService : notnull
    {
        try
        {
            var result = await call(services.GetRequiredService<TService>());
            if (successMessage is not null)
            {
                snackbar.Add(successMessage, Severity.Success);
            }
            return (true, result);
        }
        catch (Exception exception)
        {
            Report(exception);
            return (false, default);
        }
    }

    public async Task<bool> TryAsync<TService>(Func<TService, Task> call, string? successMessage = null) where TService : notnull
    {
        var (succeeded, _) = await TryAsync<TService, bool>(
            async service =>
            {
                await call(service);
                return true;
            },
            successMessage);
        return succeeded;
    }

    /// <summary>Runs a call for a background refresh: failures are ignored (null), no message is shown.</summary>
    public async Task<TResult?> QueryQuietlyAsync<TService, TResult>(Func<TService, Task<TResult>> call) where TService : notnull
    {
        try
        {
            return await call(services.GetRequiredService<TService>());
        }
        catch (MesApiException)
        {
            return default;
        }
    }

    public void Warn(string message) => snackbar.Add(message, Severity.Warning);

    public void Inform(string message) => snackbar.Add(message, Severity.Success);

    public void Report(Exception exception)
    {
        switch (exception)
        {
            case MesApiException { StatusCode: System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.Unauthorized } apiException:
                snackbar.Add(apiException.Message, Severity.Error);
                break;
            case MesApiException apiException:
                snackbar.Add(apiException.Message, Severity.Warning);
                break;
            default:
                logger.LogError(exception, "Unexpected error in UI call");
                snackbar.Add("An unexpected error occurred. It has been logged.", Severity.Error);
                break;
        }
    }
}

public static class Formatting
{
    public static string Local(DateTimeOffset? value)
    {
        return value is null ? "" : value.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    }

    public static string Humanize(Enum value)
    {
        return System.Text.RegularExpressions.Regex.Replace(value.ToString(), "(?<=[a-z])([A-Z])", " $1");
    }
}
