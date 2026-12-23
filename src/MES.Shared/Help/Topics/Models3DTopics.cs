namespace MES.Shared.Help;

/// <summary>Help for 3D models and 3D work instructions.</summary>
internal static class Models3DTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/models-3d", "3D models", "All 3D models. Upload a GLB file, search by code or name and open a model.")
            .Operation("Upload", "Press Upload model.", "Enter a code, name and revision.", "Choose a .glb file and press Upload. Files from STEP or CATIA must be converted to GLB first.")
            .Operation("Find", "Type part of the code or name in the search box.")
            .Field("Parts", "Named parts found in the file; you can show, hide and highlight them.")
            .Field("Steps", "Numbered annotations that play as a work instruction.")
            .Field("Linked to", "The number of products, routings, operations, machines and tools that open this model.")
            .Example($"Model {DemoDataSet.PumpModelCode}: a generated pump with 8 parts and 4 steps.")
            .Build();

        yield return HelpTopicBuilder.For(["/models-3d/{Id}", "/models-3d/for/{TargetKindText}/{TargetCode}"], "3D model viewer", "Look at the model, take it apart and follow its numbered steps. The same page opens from the 3D button on routings, machines and the production terminal.")
            .Operation("Look around", "Drag to rotate, scroll to zoom, right-drag to pan.", "Press Isometric, Front, Back, Left, Right or Top for a standard view.")
            .Operation("Take apart", "Move the Explode slider to move the parts away from each other.", "Press Reset to put everything back.")
            .Operation("Show parts", "Open the Parts tab.", "Clear a tick to hide a part; press a part name to highlight it and fade the rest.")
            .Operation("Follow the steps", "Open the Steps tab and press Next.", "The part of the step is highlighted and the camera moves to its view. Numbered markers on the model open the step too.")
            .Operation("Author steps", "Press New under Annotations and steps.", "Enter the step number, title and instruction, and pick the part to highlight.", "Rotate the model to the view you want, then press Use the current view behind this dialog.", "Enter the marker position as x,y,z in model units.")
            .Operation("Link to an item", "Under Shown with, choose the kind and enter its code, then press Add. Operations use the routing code, a slash and the operation number, for example RT-1/10.")
            .Operation("Replace the file", "Choose the new .glb file under Replace file; enter the new revision first. Annotations stay, so check them afterwards.")
            .Field("Retire", "A retired model is no longer offered by the 3D buttons.")
            .Example($"Open {DemoDataSet.PumpModelCode}, press Next four times, then move Explode to the right.")
            .Build();
    }
}
