namespace MES.Shared.Help;

/// <summary>Help for rework and repair orders.</summary>
internal static class ReworkTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/rework", "Rework and repair", "Report a defective unit or quantity, decide what happens to it, carry out the rework steps and re-inspect. A product that keeps failing is scrapped after the allowed attempts.")
            .Operation("Report a defective product", "Press Report defective product.", "Describe the problem. Give a serial number (the quantity is then 1) or a quantity, and the production order, material, lot and reason code if you know them.")
            .Operation("Decide what happens", "Open the order while it waits for a decision.", "Choose Rework or Repair and write the steps, one per line; Use as it is and Scrap need a written note; Return to supplier closes the order.")
            .Operation("Carry out the steps", "Open the order and press Done on each step in order. After the last step the order waits for the re-inspection.")
            .Operation("Re-inspect", "Press Passed to finish the order. Press Failed to start the next attempt; after the last allowed attempt the product is scrapped automatically.")
            .Field("Attempt", "Which try this is, out of the allowed number (three unless set at reporting).")
            .Field("Reason code", "A code of the shared reason catalog, context rework in a production report.")
            .Example("Report one housing with the serial number H-1001 and the problem 'bore too small', decide Rework with the step 'Re-bore to 25.0 mm', complete the step and press Passed.")
            .Build();
    }
}
