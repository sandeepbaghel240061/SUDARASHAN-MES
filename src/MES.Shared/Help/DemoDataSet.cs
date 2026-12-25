namespace MES.Shared.Help;

/// <summary>
/// The sample records that the demo data seeder creates in development and demo mode, and that the help examples
/// refer to. Every code starts with <see cref="CodePrefix"/> so demo records are easy to recognise and to reset.
/// </summary>
public static class DemoDataSet
{
    public const string CodePrefix = "DEMO-";

    public const string ProductFamilyCode = "DEMO-HYD";
    public const string ProductFamilyName = "Hydraulics (demo)";

    public const string SupplierCode = "DEMO-SUP-01";
    public const string SupplierName = "Precision Steels Ltd (demo)";

    public const string CustomerCode = "DEMO-CUS-01";
    public const string CustomerName = "Apex Motors Pvt Ltd (demo)";

    public const string SteelBarMaterialCode = "DEMO-RM-STEEL";
    public const string SteelBarMaterialName = "Steel bar 40 mm (demo)";

    public const string SealMaterialCode = "DEMO-CMP-SEAL";
    public const string SealMaterialName = "O-ring seal 30 mm (demo)";

    public const string PumpMaterialCode = "DEMO-FG-PUMP";
    public const string PumpMaterialName = "Hydraulic pump 100 cc (demo)";

    public const string PumpProductCode = "DEMO-PUMP-100";
    public const string PumpProductName = "Hydraulic pump 100 cc (demo)";

    public const string PumpModelCode = "DEMO-PUMP-3D";
    public const string PumpModelName = "Hydraulic pump assembly 3D (demo)";

    public const string SamplePumpModelCode = "DEMO-SAMPLE-PUMP";
    public const string SampleGearboxModelCode = "DEMO-SAMPLE-GEARBOX";
    public const string SampleFixtureModelCode = "DEMO-SAMPLE-FIXTURE";

    public const string DefectScratchCode = "DEMO-SCRATCH";
    public const string DefectDentCode = "DEMO-DENT";
    public const string DefectCrackCode = "DEMO-CRACK";
    public const string DefectLeakCode = "DEMO-LEAK";
    public const string DefectDimensionCode = "DEMO-DIM";
    /// <summary>Source type of the sample reason events; the demo reset removes the rows that carry it.</summary>
    public const string ReasonEventSourceType = "DemoData";
    public const string DeploymentProjectCode = "DEMO-LINE-3";
    public const string DeploymentProjectName = "Final assembly line 3 (demo)";
    public const string LineClearanceProcessCode = "DEMO-LINE-CLEARANCE";
    public const string DeviationProcessCode = "DEMO-DEVIATION";
    public const string BlockNokRuleCode = "DEMO-BLOCK-NOK";
    public const string StartDeviationRuleCode = "DEMO-START-DEVIATION";
    public const string TestEnvironmentCode = "DEMO-TEST";
    public const string PlantBEnvironmentCode = "DEMO-PLANT-B";
    public const string ApiServiceCode = "DEMO-API";
    public const string PortalServiceCode = "DEMO-PORTAL";
    public const string ProcessBuilderServiceCode = "DEMO-PROCESS-BUILDER";
    public const string PlantBApiServiceCode = "DEMO-PLANT-B-API";

    /// <summary>The sample project of the Process Builder (Quality defect); its items and process start with this code.</summary>
    public const string QualityDefectProjectCode = "DEMO-QD";
    public const string QualityDefectProjectName = "Quality defect (sample project)";
    /// <summary>The sample project Order management; its items and processes start with this code.</summary>
    public const string OrderManagementProjectCode = "DEMO-OM";
    public const string OrderManagementProjectName = "Order management (sample project)";

    public const string FirstOperatorNumber = "DEMO-OP-01";
    public const string SecondOperatorNumber = "DEMO-OP-02";

    /// <summary>Organization sample created by the older development seed; the help examples use it as well.</summary>
    public const string SamplePlantCode = "PUN1";
    public const string SampleLineCode = "L1";
    public const string SampleWorkCenterCode = "WC10";
    public const string SampleMachineCode = "TRQ-0001";
}
