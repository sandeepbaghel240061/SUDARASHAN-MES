namespace MES.Shared.Help;

/// <summary>Help for reporting and analytics.</summary>
internal static class AnalyticsTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/reporting", "Reports", "Choose a subject, columns, filters and grouping. Reports read only offered fields and never run SQL.")
            .Operation("Build", "Pick a dataset and columns; press Add filter for conditions; choose grouping.")
            .Operation("Run and export", "Press Run, then Export CSV.")
            .Operation("Save", "Press Save report with a name; press Delete saved report to remove it.")
            .Example("Dataset Production orders, columns number, product, quantity, filter status = Completed, group by product.")
            .Build();

        yield return HelpTopicBuilder.For("/analytics", "Analytics", "KPIs of the last 30 days, daily trends with a forecast and days that stand out.")
            .Operation("Analyze", "Pick the plant and press Analyze.")
            .Field("OEE", "Availability x performance x quality.")
            .Example($"Plant {DemoDataSet.SamplePlantCode}: OEE 78 %, forecast 80 % next week.")
            .Build();

        yield return HelpTopicBuilder.For("/analytics/digital-twin", "Digital twin", "The plant as it is now: machine states, open Andon calls and orders in progress, refreshed every 10 seconds.")
            .Operation("Look", "Read the plant picture; press Refresh to update now.")
            .Example($"{DemoDataSet.SampleMachineCode} is running, one open Andon call at {DemoDataSet.SampleWorkCenterCode}.")
            .Build();
    }
}
