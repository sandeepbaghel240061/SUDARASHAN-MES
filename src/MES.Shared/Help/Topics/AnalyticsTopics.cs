namespace MES.Shared.Help;

/// <summary>Help for reporting and analytics.</summary>
internal static class AnalyticsTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/reporting/schedules", "Scheduled reports", "Send a saved report by e-mail as a CSV file every day, week or month.")
            .Operation("Add a schedule", "Choose a saved report, how often, the hour (UTC) and the e-mail addresses separated by semicolons, then press Add schedule.", "The mail server must be set up in the Configuration Manager (Notification settings), otherwise nothing is sent.")
            .Operation("Send now", "Press Send now to mail the report immediately. The next scheduled time does not change.")
            .Operation("Switch off", "A switched-off schedule sends nothing; switch it on again to continue.")
            .Field("Last run", "Shows when the report was sent and the reason when sending failed.")
            .Example("Every Monday at 05:00 UTC the production-orders report goes to the plant manager and the planner.")
            .Build();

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
