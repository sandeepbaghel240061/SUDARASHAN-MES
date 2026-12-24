namespace MES.Domain.Rework;

/// <summary>What is done with a unit or quantity that failed inspection or was found defective.</summary>
public enum ReworkDisposition
{
    /// <summary>Bring the product back to specification by repeating or adding process steps.</summary>
    Rework = 1,

    /// <summary>Fix the product so that it is usable, possibly not exactly to the original specification.</summary>
    Repair = 2,

    /// <summary>Accept the product as it is. Needs a written justification (concession).</summary>
    UseAsIs = 3,

    /// <summary>Destroy the product. It cannot be used.</summary>
    Scrap = 4,

    /// <summary>Send the material back to the supplier.</summary>
    ReturnToSupplier = 5,
}

public enum ReworkStatus
{
    /// <summary>Reported, waiting for the decision what to do.</summary>
    Open = 1,

    /// <summary>The decision is rework or repair and the steps are being carried out.</summary>
    InProgress = 2,

    /// <summary>All steps are done and the product waits for the re-inspection.</summary>
    AwaitingReinspection = 3,

    /// <summary>Finished: the product passed the re-inspection, was accepted as it is or was returned to the supplier.</summary>
    Completed = 4,

    /// <summary>Finished: the product was scrapped.</summary>
    Scrapped = 5,

    Cancelled = 6,
}
