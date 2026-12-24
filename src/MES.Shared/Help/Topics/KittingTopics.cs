namespace MES.Shared.Help;

/// <summary>Help for kits staged for production orders.</summary>
internal static class KittingTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/kits", "Kitting and staging", "A kit gathers the material of one production order, so that the line gets everything at once. Pick the lines, stage the kit, then issue it to the order.")
            .Operation("Create a kit", "Enter the production order number and, if you like, the staging area; press Create kit.", "Every open component of the order becomes a line. Serial-controlled components are left out. Backflushed components are staged but production consumes them. A shortage in the plant is shown on the line.")
            .Operation("Pick", "Record each pick with quantity, storage location and, for lot-controlled material, the lot. A line is picked from one place; clear the pick to change the source.", "When all lines are fully picked the kit is Staged.")
            .Operation("Issue to the order", "Press Issue to order on a staged kit. Stock is issued line by line, with genealogy and consumption on the order.")
            .Field("Percent picked", "Picked quantity of all lines compared with the required quantity.")
            .Field("Short at creation", "Quantity that was not usable in the plant when the kit was made.")
            .Example("Create a kit for an order, pick the steel from lot L1, and issue the staged kit; the order then shows the steel as consumed.")
            .Build();
    }
}
