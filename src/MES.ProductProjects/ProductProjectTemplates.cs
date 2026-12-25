using MES.Domain.MasterData;

namespace MES.ProductProjects;

/// <summary>Ready-made product projects to start from. The sample can be copied for any other product.</summary>
public static class ProductProjectTemplates
{
    /// <summary>Centrifugal pump: 5 components, 4 operations, serialized with one serial number per unit.</summary>
    public static ProductProjectRequest CentrifugalPump(string productCode = "SAMPLE-PUMP")
    {
        return new ProductProjectRequest(
            productCode,
            "Sample centrifugal pump",
            IsSerialized: true,
            Components:
            [
                new ProjectComponentRequest($"{productCode}-CASING", "Pump casing", 1, "PC", 10),
                new ProjectComponentRequest($"{productCode}-IMPELLER", "Impeller", 1, "PC", 20),
                new ProjectComponentRequest($"{productCode}-SHAFT", "Shaft", 1, "PC", 20),
                new ProjectComponentRequest($"{productCode}-SEAL", "Mechanical seal", 2, "PC", 20),
                new ProjectComponentRequest($"{productCode}-BOLT", "Fastening bolt M8", 8, "PC", 30)
            ],
            Operations:
            [
                new ProjectOperationRequest(10, "Prepare casing", OperationType.Processing, 60, 300, "Clean the casing and check the bearing seat."),
                new ProjectOperationRequest(20, "Assemble rotor", OperationType.Assembly, 180, 0, "Fit the shaft, impeller and seals."),
                new ProjectOperationRequest(30, "Close and tighten", OperationType.Assembly, 120, 0, "Fit the cover and tighten the bolts crosswise."),
                new ProjectOperationRequest(40, "Pressure test", OperationType.Test, 90, 0, "Test at 1.5 times the working pressure for one minute.")
            ],
            UnitCode: "PC",
            SerialPattern: "PMP-{YY}-{SEQ}");
    }
}
