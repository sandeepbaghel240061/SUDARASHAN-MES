namespace MES.Application.Abstractions;

/// <summary>Forecast of a number series produced by the Python analytics service.</summary>
public sealed record PythonForecastResult(
    IReadOnlyList<double> Forecast,
    IReadOnlyList<double> LowerBound,
    IReadOnlyList<double> UpperBound,
    string Method);

/// <summary>Points of a number series that the Python analytics service finds unusual.</summary>
public sealed record PythonAnomalyResult(
    IReadOnlyList<int> AnomalyIndexes,
    IReadOnlyList<double> Scores,
    double Threshold,
    string Method);

public sealed record PythonServiceStatus(bool IsConfigured, bool IsReachable, string? Version, string? Message);

/// <summary>Raised when the Python service is not configured, cannot be reached or answers with an error.</summary>
public sealed class PythonServiceException(string message) : Exception(message);

/// <summary>
/// Client of the optional Python analytics service (services/python-analytics). The address and the key are
/// configured in the host (section "Analytics:PythonService"), never by users, so users cannot make the server call
/// other addresses.
/// </summary>
public interface IPythonServiceClient
{
    bool IsConfigured { get; }

    Task<PythonServiceStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    /// <param name="seasonLength">Points per season (7 for a weekly pattern in daily data), or 0 for none.</param>
    Task<PythonForecastResult> ForecastAsync(
        IReadOnlyList<double> values,
        int horizon,
        int seasonLength,
        CancellationToken cancellationToken = default);

    Task<PythonAnomalyResult> DetectAnomaliesAsync(
        IReadOnlyList<double> values,
        double threshold,
        CancellationToken cancellationToken = default);
}
