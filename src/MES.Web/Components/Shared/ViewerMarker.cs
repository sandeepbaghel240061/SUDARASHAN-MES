namespace MES.Web.Components.Shared;

/// <summary>A marker drawn on the 3D viewer by a page (for example a defect). The position is "x,y,z" in model units.</summary>
public sealed record ViewerMarker(Guid Id, string Label, string Title, string Position, string CssClass, string? PartName);

/// <summary>A point the user clicked on the model, with the part under it (null when the part has no name).</summary>
public sealed record ModelPick(string? PartName, string Position);

/// <summary>The colour a part gets in the heat-map.</summary>
public sealed record PartColour(string PartName, string ColourHex);
