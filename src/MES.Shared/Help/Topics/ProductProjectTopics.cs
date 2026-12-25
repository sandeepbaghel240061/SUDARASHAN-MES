namespace MES.Shared.Help;

/// <summary>Help for the product project screen and the serial number schemes.</summary>
internal static class ProductProjectTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/product-projects", "Product projects", "Set up one product from end to end in one screen: finished-good material, components, product, released BOM, released routing and the serial number scheme. Then run a sample order through it to see the whole flow. Copy the sample for any other product.")
            .Operation("Try the sample", "Press Fill with the sample pump, then Create project.", "The project is created with the code SAMPLE-PUMP: five components, four operations and serial numbers like PMP-26-00001. The BOM and the routing are released at once, so no second person has to approve them.")
            .Operation("Run a sample order", "In the product list press Run 3 units (change the number below the list first if you like).", "The order is created and released on the production line, the unit numbers are generated, every operation is started and every unit is reported good with its serial number, the order completes and the units are received into stock.")
            .Operation("Make your own product", "Press Start empty, or change the sample. Enter the product code and name, tick Serialized if every unit needs its own number, and list the components and the operations.", "Components need a material code, a name and the quantity for one unit. Operations need a number, a name and a cycle time per unit. Press Create project.")
            .Field("Serialized", "On: each unit gets a unique serial number and is booked one by one. Off: only quantities are booked.")
            .Field("Serial pattern", "Must contain {SEQ}, the running number. {YY} is the year and {MATERIAL} the material code.")
            .Field("Used at operation", "The operation where the component is used; backflushed components are consumed when that operation reports.")
            .Field("Plant and work center", "Where the operations run. Empty means plant PUN1 and work center WC10 of the development data.")
            .Example("Create SAMPLE-PUMP, run 3 units, then open Serial numbers in the inventory menu to see PMP-26-00001 to PMP-26-00003 in stock. Run it again: the numbers continue with 00004.")
            .Build();

        yield return HelpTopicBuilder.For("/serial-schemes", "Serial number schemes", "How the serial numbers of each serialized material are generated. A number is never given twice for the same material.")
            .Operation("Change a scheme", "Press Change on the material.", "Set the pattern, the number of digits, the first number and when the numbering restarts (never, every year or month).")
            .Operation("See the next numbers", "Press Preview 5.", "The next five numbers are shown without using them.")
            .Field("Pattern", "Text with the part {SEQ} for the running number, for example SN{YY}-{SEQ}.")
            .Field("Restart numbering", "Never: one continuous series. Yearly or monthly: the running number starts again at the first number in a new period.")
            .Example("Pattern PMP-{YY}-{SEQ} with 5 digits gives PMP-26-00001.")
            .Build();
    }
}
