namespace MES.Shared.Help;

/// <summary>Help for the portal pages that operators use to fill in forms made in the Process Builder.</summary>
internal static class CustomFormTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/forms", "Forms", "The forms that developers published in the Process Builder (Custom items). Each form saves a row in a table or starts a process.")
            .Operation("Open a form", "Press the name of the form in the list.")
            .Field("Code", "The identifier the developer gave the form.")
            .Example("A form QUALITY-NOTE saves a short note in a table for the shift.")
            .Build();

        yield return HelpTopicBuilder.For("/projects/{ProjectCode}/{EntryKey}", "Project screen", "A screen of a project (solution) that developers made in the Process Builder: a form, a list of rows, a dashboard or a button that starts a process.")
            .Operation("Fill in a form", "Enter the values and press Submit. A defect code is chosen from the shared reason catalog.")
            .Operation("Read a list", "The newest 200 rows of the table are shown.")
            .Operation("Read a dashboard", "Each tile shows a number; a Pareto tile ranks the items and shows the cumulative share.")
            .Field("Menu", "Projects appear in the left menu only when they are switched on and you are allowed to use them.")
            .Example("Quality defect > Pareto shows which defect codes cost the most.")
            .Build();

        yield return HelpTopicBuilder.For("/forms/{Code}", "Fill in a form", "Enter the values and press Submit. Fields marked * are required.")
            .Operation("Submit", "Fill in the fields and press Submit.", "The values are checked; a message shows what was saved or which process was started.")
            .Field("Default values", "Start filled in; change them if needed.")
            .Example("Enter order number and note, then press Submit.")
            .Build();
    }
}
