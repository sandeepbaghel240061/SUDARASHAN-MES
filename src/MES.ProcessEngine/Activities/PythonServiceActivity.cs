using System.Globalization;
using MES.Application.Abstractions;
using MES.Domain.ProcessEngine;
using Microsoft.Extensions.DependencyInjection;

namespace MES.ProcessEngine.Activities;

/// <summary>
/// Calls the Python analytics service (forecast or anomaly detection) over a series of numbers. The address of the
/// service is part of the host configuration (Analytics:PythonService), so a process design cannot choose where the
/// call goes.
/// </summary>
internal sealed class PythonServiceActivity : IProcessActivity
{
    private const int MaximumValues = 5000;

    public ActivityDescriptor Descriptor { get; } = new(
        ActivityTypes.PythonService,
        "Python service",
        ActivityCategories.Data,
        "Sends a series of numbers to the Python analytics service. 'forecast' stores the next values (result.forecast, result.lower, result.upper as comma separated numbers); 'anomalies' stores result.anomalyCount and result.anomalyIndexes. The step fails when the service is not configured or not reachable.",
        "code",
        [
            new ActivitySettingInfo("service", "Service", ActivitySettingKind.Choice, true, null, ["forecast", "anomalies"], "forecast"),
            new ActivitySettingInfo("values", "Values", ActivitySettingKind.Template, true, "Comma separated numbers, for example: {{dailyScrap}}"),
            new ActivitySettingInfo("horizon", "Values to forecast", ActivitySettingKind.Number, false, "Default 7, at most 60", DefaultValue: "7"),
            new ActivitySettingInfo("seasonLength", "Season length", ActivitySettingKind.Number, false, "Points per season, for example 7 for a weekly pattern in daily values; 0 for none", DefaultValue: "0"),
            new ActivitySettingInfo("threshold", "Anomaly threshold", ActivitySettingKind.Number, false, "Modified z-score, default 3.5", DefaultValue: "3.5"),
            new ActivitySettingInfo("resultVariable", "Result variable prefix", ActivitySettingKind.Variable, false, "Default: python", DefaultValue: "python"),
        ],
        ["ok", "failed"]);

    public IEnumerable<string> Validate(ProcessNode node)
    {
        var service = node.Setting("service");
        if (service is not null && service is not ("forecast" or "anomalies"))
        {
            yield return "The service must be 'forecast' or 'anomalies'.";
        }
    }

    public async Task<ActivityResult> ExecuteAsync(ActivityContext context, CancellationToken cancellationToken)
    {
        var service = context.Setting("service") ?? "forecast";
        var resultPrefix = context.Setting("resultVariable") ?? "python";
        var valuesText = context.RenderSetting("values");
        if (!TryParseValues(valuesText, out var values, out var problem))
        {
            return ActivityResult.Fail(problem);
        }
        var horizon = (int)Math.Clamp(context.NumberSetting("horizon") ?? 7, 1, 60);
        var seasonLength = (int)Math.Clamp(context.NumberSetting("seasonLength") ?? 0, 0, 366);
        var threshold = (double)(context.NumberSetting("threshold") ?? 3.5m);

        if (context.IsSimulation)
        {
            context.SetVariable($"{resultPrefix}.forecast", context.SimulatedValue() ?? "0");
            context.SetVariable($"{resultPrefix}.anomalyCount", 0m);
            return ActivityResult.Next("ok", $"simulation: would call the Python service '{service}' with {values.Count} values");
        }

        var client = context.Services.GetRequiredService<IPythonServiceClient>();
        if (!client.IsConfigured)
        {
            return ActivityResult.Fail("The Python analytics service is not configured (Analytics:PythonService).");
        }
        try
        {
            if (service == "forecast")
            {
                var forecast = await client.ForecastAsync(values, horizon, seasonLength, cancellationToken);
                context.SetVariable($"{resultPrefix}.forecast", Join(forecast.Forecast));
                context.SetVariable($"{resultPrefix}.lower", Join(forecast.LowerBound));
                context.SetVariable($"{resultPrefix}.upper", Join(forecast.UpperBound));
                return ActivityResult.Next("ok", $"forecast of {forecast.Forecast.Count} values ({forecast.Method})");
            }
            var anomalies = await client.DetectAnomaliesAsync(values, threshold, cancellationToken);
            context.SetVariable($"{resultPrefix}.anomalyCount", (decimal)anomalies.AnomalyIndexes.Count);
            context.SetVariable($"{resultPrefix}.anomalyIndexes", string.Join(',', anomalies.AnomalyIndexes));
            return ActivityResult.Next("ok", $"{anomalies.AnomalyIndexes.Count} anomalies in {values.Count} values ({anomalies.Method})");
        }
        catch (PythonServiceException exception)
        {
            return ActivityResult.Fail(exception.Message);
        }
    }

    private static bool TryParseValues(string text, out List<double> values, out string problem)
    {
        values = [];
        problem = "";
        var parts = text.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
        {
            problem = "The service needs at least 3 numbers.";
            return false;
        }
        if (parts.Length > MaximumValues)
        {
            problem = $"At most {MaximumValues} values can be sent.";
            return false;
        }
        foreach (var part in parts)
        {
            if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
            {
                problem = $"'{part}' is not a number.";
                return false;
            }
            values.Add(number);
        }
        return true;
    }

    private static string Join(IEnumerable<double> numbers)
    {
        return string.Join(',', numbers.Select(number => number.ToString("0.####", CultureInfo.InvariantCulture)));
    }
}
