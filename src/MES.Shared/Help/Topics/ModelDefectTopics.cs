namespace MES.Shared.Help;

/// <summary>Help for quality defects recorded on 3D models.</summary>
internal static class ModelDefectTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/model-defects", "Defects on 3D models", "Lists the 3D models with the number of defects recorded on them. Open a model to record defects or to see where defects pile up.")
            .Operation("Open a model", "Find the model in the list; use the search box for part of its code or name.", "Press Open to record and review defects, or Mapping to say what each part is.")
            .Field("Open defects", "Defects that are not yet resolved or cancelled.")
            .Field("Parts mapped", "How many parts of the model are linked to a material, operation, machine or tool.")
            .Example($"Open {DemoDataSet.SamplePumpModelCode}: it has demo defects on the pump housing, the impeller and the shaft seal.")
            .Build();

        yield return HelpTopicBuilder.For("/model-defects/{ModelId}", "Record and review defects on a 3D model", "Click the place of a defect on the 3D model and record it. Colour the model by defects, look at the list and the Pareto chart, and report a nonconformance when needed.")
            .Operation("Record a defect", "On the Record tab press Place a defect.", "Click on the model where you found the defect; the part under the click is shown. If the model is taken apart, set Explode to 0 first.", "Choose the defect type and the reason, enter the quantity and, if you have them, the production order, lot and serial number.", "Add a photo if you have one, tick Also report a nonconformance if the quality module must handle it, and press Save defect.")
            .Operation("Find a defect again", "Open the Defects tab and press a defect: the camera turns to the place and the part is highlighted.", "You can also press the red marker on the model.")
            .Operation("See where defects pile up", "Switch on Colour by defects above the model; parts turn from yellow to red the more defects they have.", "Choose what counts: number of defects, quantity or severity score.", "Use the filter bar (period, order, lot, serial number, status) and press Apply filter.")
            .Operation("Rank the causes", "Open the Pareto tab and choose Component, Defect type or Reason; the longest bar is the biggest cause.")
            .Operation("Close a defect", "Open the defect in the Defects tab and press Resolve with a comment on how it was dealt with, or Cancel defect when it was recorded by mistake.", "Press Report NCR to send an open defect to the quality module.")
            .Operation("Use it inside a form (web component)", "In the Process Builder open a custom form, add a field of kind Component and write <mes-defects-3d model=\"MODEL-CODE\"></mes-defects-3d>; the buttons under the box insert attributes.", "Add order, lot or serial to fix the context, mode=\"view\" to look only, heat-map to start coloured, and height, tab, metric, pareto-by or language to adjust it.", "A tag that does not exist or a wrong value is an error and the form is not saved; an attribute that does not exist is only a warning.", "Link to output: link-part, link-defect and link-defect-count copy the clicked part, the last recorded defect number and the open defect count into other text fields of the form.")
            .Field("Defect type", "From the defect catalog of the quality module; it sets the default severity.")
            .Field("Reason", "A code of the shared reason catalog (Reason codes). Some codes also report a nonconformance by themselves.")
            .Field("Severity", "Critical, major or minor. Leave empty to take the default of the defect type.")
            .Field("Component", "What the part is in the MES (from the mapping), copied into the defect when it is recorded.")
            .Example($"Open {DemoDataSet.SamplePumpModelCode}, switch on Colour by defects and open the Pareto tab: the pump housing and the shaft seal lead.")
            .Build();

        yield return HelpTopicBuilder.For("/model-defects/{ModelId}/mapping", "Map model parts to MES items", "Say which BOM component, operation, machine part, tool or product each named part of the 3D model is. Defects are then counted per real item.")
            .Operation("Use suggestions", "Press Suggest from names; parts whose names look like a material, tool or machine get proposals.", "Untick the wrong ones and press Accept. Nothing is saved before you accept.")
            .Operation("Map by hand", "Under Map a part by hand choose the part and the kind of item, enter its code and press Add.", "An operation code is the routing code, a slash and the operation number, for example RT-1/10.")
            .Operation("Change a mapping", "Press the bin icon to remove a mapping, then add the right one. A part can have one mapping of each kind.")
            .Field("Kind", "BOM component (material), operation, machine part (machine), tool or product.")
            .Field("How", "By hand, or suggested and accepted by a person.")
            .Example($"On {DemoDataSet.SamplePumpModelCode} the pump housing is mapped to the material {DemoDataSet.SteelBarMaterialCode}.")
            .Build();
    }
}
