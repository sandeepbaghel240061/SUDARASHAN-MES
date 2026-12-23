namespace MES.Shared.Help;

/// <summary>Help for the shared reason catalog, the Pareto analysis and the machine stop reasons.</summary>
internal static class ReasonCodeTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/reason-codes", "Reason catalog", "The one list of reasons that every module uses: scrap and rework in production reports, holds, cancellations, machine stops, rejected material, maintenance and nonconformances. Quality reads it to raise cases and to rank causes.")
            .Operation("Start with the starter catalog", "Press Load starter catalog.", "About 50 ready codes are created in groups (Scrap, Rework, Downtime, Hold, Cancellation, Material reject, Maintenance, Defect). Codes that exist are left alone.")
            .Operation("Add a code", "Press New reason code.", "Enter a code and a name, choose the category and where the code may be chosen.", "Choose a group (parent) to place it in the hierarchy, and press Save.")
            .Operation("Make quality react", "Edit a code and open Quality rule.", "Choose Raise a nonconformance, or raise it and block the lot.", "Enter the smallest quantity that should raise a case (0 = every time) and a defect code. While a case for the same reason and order or lot is open, new events are added to it.")
            .Operation("Retire a code", "Press Retire on the row. Screens no longer offer it, and past events keep it. Reactivate brings it back.")
            .Operation("Add a language", "Press Languages, enter the language (for example de or hi) and the name in that language.", "Pickers show the name in the language of the signed-in person and fall back to the default name.")
            .Operation("Bring old free text along", "Press Import old scrap reasons.", "Each different free-text scrap reason of old production reports becomes a retired code and the old reports become events, so history is ranked next to new data. Nothing in the old reports is changed. Review the new codes here and reactivate the ones you want to keep.")
            .Field("Used in", "The places where the code is offered, for example Scrap report or Machine downtime. A code cannot be used anywhere else.")
            .Field("Severity", "Used as the severity of a nonconformance raised from the code.")
            .Field("Recorded", "How many events carry the code.")
            .Field("✎", "The person must type a comment as well.")
            .Example("Open SCRAP-MATERIAL: its quality rule raises a nonconformance and blocks the lot. Report scrap with this code on the operator terminal and look at Quality > Nonconformances.")
            .Build();

        yield return HelpTopicBuilder.For("/reason-codes/analysis", "Pareto across modules", "Which reasons cost the most in all modules together, and which of them raised quality cases. Recent data is read from the live database, older data from the historical database.")
            .Operation("Rank the reasons", "Choose the period and, if you like, one category.", "Choose what to rank by: times recorded, quantity (scrap and rework) or minutes (machine stops).")
            .Operation("See groups instead of single codes", "Switch on Group by parent code to add the children of a group together.")
            .Operation("Open a quality case", "In Latest events that raised a quality case press the nonconformance number.")
            .Field("Share and Cumulative", "Share of the total, and the running total from the biggest reason down. The first reasons that reach about 80 % are the ones to attack first.")
            .Field("Use by module", "How production, machines, material, maintenance and quality use the catalog in the period.")
            .Example("Choose Last 90 days and Rank by Quantity: SCRAP-DIMENSION and SCRAP-SURFACE lead the demo data.")
            .Build();

        yield return HelpTopicBuilder.For("/reason-codes/downtime", "Machine stops", "Each period in which a machine was down or idle, and the reason for it. Give the stops a reason so they appear in the Pareto next to scrap and holds.")
            .Operation("Explain a stop", "Choose the machine and the period; leave Only stops without a reason on.", "Press Give reason, choose the code and add a comment when the code asks for one, then press Save reason.")
            .Operation("Change a reason", "Switch off Only stops without a reason, press Change on the stop and choose another code. A stop whose reason already raised a nonconformance cannot be changed.")
            .Field("Minutes", "The length of the stop; a stop that is still going counts until now.")
            .Field("Quality case", "Reasons such as DT-QUALITY raise a nonconformance when you save them.")
            .Example("Choose machine TRQ-0001, press Give reason on a stop and choose DT-TOOLCHANGE.")
            .Build();
    }
}
