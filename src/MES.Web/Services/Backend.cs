using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Infrastructure.Security;
using MudBlazor;

namespace MES.Web.Services;

/// <summary>
/// Runs application-service calls from components. Each call gets its own DI scope (and therefore its own
/// DbContext unit of work), carrying the circuit's principal, so long-lived circuits never share stale
/// tracked entities. Expected business errors are shown as snackbar messages.
/// </summary>
public sealed class Backend(
    IServiceScopeFactory scopes,
    IPrincipalAccessor circuitPrincipal,
    ISnackbar snackbar,
    ILogger<Backend> logger)
{
    public async Task<T> QueryAsync<TService, T>(Func<TService, Task<T>> call) where TService : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IPrincipalAccessor>().Principal = circuitPrincipal.Principal;
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>Runs a call and reports failures to the user. Returns default when it failed.</summary>
    public async Task<(bool Ok, T? Result)> TryAsync<TService, T>(
        Func<TService, Task<T>> call,
        string? successMessage = null) where TService : notnull
    {
        try
        {
            var result = await QueryAsync(call);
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

    public async Task<bool> TryAsync<TService>(
        Func<TService, Task> call,
        string? successMessage = null) where TService : notnull
    {
        var (succeeded, _) = await TryAsync<TService, bool>(async item => {
            await call(item);
            return true;
        }, successMessage);
        return succeeded;
    }

    public Task<bool> HasPermissionAsync(string permission)
    {
        return QueryAsync<IAccessGuard, bool>(accessGuard => accessGuard.HasAsync(permission));
    }

    /// <summary>Shows a warning to the user (for example a missing choice in a form).</summary>
    public void Warn(string message)
    {
        snackbar.Add(message, Severity.Warning);
    }

    /// <summary>Shows a success message to the user.</summary>
    public void Inform(string message)
    {
        snackbar.Add(message, Severity.Success);
    }

    public void Report(Exception exception)
    {
        switch (exception)
        {
            case ValidationFailedException otherException:
                snackbar.Add(
                    string.Join(" ", otherException.Errors.SelectMany(entry => entry.Value)),
                    Severity.Warning);
                break;
            case DomainException or ConflictException or NotFoundException:
                snackbar.Add(exception.Message, Severity.Warning);
                break;
            case MES.Application.Licensing.LicenceLimitException:
                snackbar.Add(exception.Message, Severity.Warning);
                break;
            case ForbiddenException or UnauthenticatedException:
                snackbar.Add(exception.Message, Severity.Error);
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
