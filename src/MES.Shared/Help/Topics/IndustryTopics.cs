namespace MES.Shared.Help;

/// <summary>Help for the automotive, pharmaceutical and electronics packages.</summary>
internal static class IndustryTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/automotive/fmea", "FMEA", "Design and process failure mode and effects analysis. Rate severity, occurrence and detection from 1 to 10.")
            .Operation("Create", "Press New FMEA, then Open it and press Add line.")
            .Operation("Act on risks", "For high-priority lines press Plan action, then Complete when done.")
            .Operation("Release", "Press Release; high risks need an action first. Make obsolete retires it.")
            .Field("RPN / AP", "Severity x occurrence x detection; Action Priority says if action is needed.")
            .Example("Failure 'Seal missing': severity 8, occurrence 3, detection 4, RPN 96.")
            .Build();

        yield return HelpTopicBuilder.For("/automotive/ppap", "PPAP submissions", "Production part approval: the 18 elements for the level, submission and customer decision.")
            .Operation("Create", "Press New submission, pick part, customer and level.")
            .Operation("Complete elements", "Open it, press Edit on each element and mark it complete.")
            .Operation("Submit and record", "Press Submit to customer, then Record customer decision.")
            .Example($"Submission for {DemoDataSet.PumpProductCode} to {DemoDataSet.CustomerCode}, level 3.")
            .Build();

        yield return HelpTopicBuilder.For("/pharmaceutical/batch-review", "Batch record review", "Review by exception: checklist plus open nonconformances and inspection lots. Release or reject with an electronic signature by someone other than the reviewer.")
            .Operation("Review", "Press Open review for a batch; Record each checklist answer.")
            .Operation("Find problems", "Press Look for new problems.")
            .Operation("Finish", "Press Complete review, then a different person presses Release batch or Reject batch and signs.")
            .Example("Batch B-2026-014 has all items answered and no open deviations: release.")
            .Build();

        yield return HelpTopicBuilder.For("/electronics/solder-paste", "Solder paste", "Jars from refrigerator to printer: warm-up, time out and time on the stencil.")
            .Operation("Track a jar", "Register jar, Take out, Open and load, Used up or Discard.")
            .Field("Warm-up", "Minimum time out of the fridge before opening.")
            .Example("Jar SP-001 taken out 08:00; it may be opened after 10:00.")
            .Build();

        yield return HelpTopicBuilder.For("/electronics/moisture", "Moisture sensitive components", "Floor life of reels and trays. Expired parts must be baked.")
            .Operation("Track", "Register package; Open when removed from the dry bag; Store dry; Used up; Bake; Scrap.")
            .Example("MSL 3 reel with 168 h floor life; 100 h used, 68 h left.")
            .Build();
    }
}
