namespace MES.Domain.Electronics;

/// <summary>Moisture sensitivity level of a component package (IPC/JEDEC J-STD-020).</summary>
public enum MoistureSensitivityLevel
{
    Level1 = 1,
    Level2 = 2,
    Level2A = 3,
    Level3 = 4,
    Level4 = 5,
    Level5 = 6,
    Level5A = 7,
    /// <summary>Mandatory bake before use; the floor life is the time on the bag label.</summary>
    Level6 = 8,
}

public enum MoistureItemStatus
{
    /// <summary>In the sealed dry bag. The floor life clock is not running.</summary>
    Sealed = 1,
    /// <summary>Out of the bag; the floor life clock is running.</summary>
    Exposed = 2,
    /// <summary>Back in a dry cabinet or resealed bag after exposure; the clock is paused.</summary>
    DryStored = 3,
    /// <summary>Scrapped. Final.</summary>
    Scrapped = 4,
    /// <summary>Fully used. Final.</summary>
    Consumed = 5,
}

public enum SolderPasteStatus
{
    /// <summary>In the refrigerator.</summary>
    Refrigerated = 1,
    /// <summary>Taken out and warming up to room temperature; may not be opened yet.</summary>
    Thawing = 2,
    /// <summary>Opened and in use on a stencil.</summary>
    InUse = 3,
    /// <summary>Used up. Final.</summary>
    Consumed = 4,
    /// <summary>Discarded (expired, out of life or contaminated). Final.</summary>
    Discarded = 5,
}
