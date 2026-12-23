namespace MES.Shared.Help;

/// <summary>Help for the master data screens.</summary>
internal static class MasterDataTopics
{
    public static IEnumerable<HelpTopic> Create()
    {
        yield return HelpTopicBuilder.For("/master-data/units", "Units of measure", "Units and conversion factors. Conversions work both ways and chain automatically (MG to G to KG).")
            .Operation("Create a unit", "Press New unit.", "Enter code, name, category and decimal places.", "Save.")
            .Operation("Add a conversion", "Open the unit, press Add, pick the target unit and the factor.")
            .Operation("Test a conversion", "Press Convert, type a quantity and read the result.")
            .Field("Decimal places", "Rounding used for quantities in this unit.")
            .Example("Convert 2500 G to KG gives 2.5 KG. PC (piece) has 0 decimals, KG has 3.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/product-families", "Product families", "Group products and materials by family and industry.")
            .Operation("Create a family", "Press New family.", "Enter code, name and industry.", "Save.")
            .Field("Industry", "Automotive, Pharmaceutical, Electronics or General; it switches on industry-specific features.")
            .Example($"Family {DemoDataSet.ProductFamilyCode} '{DemoDataSet.ProductFamilyName}', industry Automotive.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/materials", "Material master", "Raw materials, components, semi-finished and finished goods. Lifecycle: Draft, Active, Blocked or Obsolete.")
            .Operation("Create a material", "Press New material.", "Enter number, name, type and base unit.", "Tick Lot controlled or Serial controlled when it must be traced.", "Save; the material starts as Draft.")
            .Operation("Activate a material", "Open the material and change its status to Active so it can be used in BOMs and stock.")
            .Operation("Import or export", "Press Export CSV to get a template, or Import CSV to load many rows.")
            .Field("Base unit", "The unit all stock quantities are kept in.")
            .Field("Lot controlled", "Every receipt needs a lot number; required for traceability.")
            .Field("Shelf life days", "Days after production or receipt until the lot expires.")
            .Example($"Create {DemoDataSet.SteelBarMaterialCode} '{DemoDataSet.SteelBarMaterialName}', type RawMaterial, base unit KG, lot controlled, shelf life empty.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/products", "Product master", "Products with controlled revisions (draft, review, released) and variants.")
            .Operation("Create a product", "Press New product.", "Enter code, name, family, base unit and, if it is sold as a material, the material.", "Save.")
            .Example($"Create {DemoDataSet.PumpProductCode} '{DemoDataSet.PumpProductName}' in family {DemoDataSet.ProductFamilyCode}, base unit PC.")
            .Field("Revision", "A controlled version. Only a released revision can be used in production.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/products/{Id}", "Product detail and revisions", "One product with its revisions.")
            .Operation("Edit the product", "Press Edit, change the fields and save.")
            .Operation("Create a revision", "Press New revision, describe the change and save; it starts as Draft.")
            .Operation("Release a revision", "Press Submit for review; a second person presses Approve (or Reject with a reason).")
            .Operation("Retire a revision", "Press Make obsolete on a released revision.")
            .Field("Approver", "Must differ from the person who submitted (four-eyes principle).")
            .Example($"For {DemoDataSet.PumpProductCode}: create revision B 'Seal changed to 30 mm', submit, then ask a colleague to approve.")
            .Build();

        yield return HelpTopicBuilder.For(["/master-data/suppliers", "/master-data/customers"], "Suppliers and customers", "Business partners. Suppliers have an approval status; both can carry an ERP reference.")
            .Operation("Create a partner", "Press New.", "Enter code, name, contact, e-mail, phone and country.", "Save.")
            .Operation("Approve a supplier", "Open the supplier and change the approval status to Approved before receiving goods from it.")
            .Field("ERP reference", "The number of this partner in your ERP; used by integration flows.")
            .Example($"Supplier {DemoDataSet.SupplierCode} '{DemoDataSet.SupplierName}' and customer {DemoDataSet.CustomerCode} '{DemoDataSet.CustomerName}'.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/operators", "Operator master", "Shop-floor personnel and their badges.")
            .Operation("Create an operator", "Press New operator.", "Enter employee number, name, plant and badge.", "Optionally link a user account.", "Save.")
            .Field("Badge", "Scanned at the terminal to identify the operator.")
            .Example($"{DemoDataSet.FirstOperatorNumber} Asha Patil, plant {DemoDataSet.SamplePlantCode}, badge DEMO-B01.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/operations", "Operation master", "Reusable operation definitions with standard setup and cycle times used by routings.")
            .Operation("Create an operation", "Press New operation.", "Enter code, name, setup minutes and cycle seconds.", "Save.")
            .Field("Cycle time", "Time to make one unit; used by scheduling and OEE.")
            .Example("Operation 'TORQUE' Tighten housing bolts, setup 10 minutes, cycle 45 seconds.")
            .Build();

        yield return HelpTopicBuilder.For("/master-data/tools", "Tool master", "Basic tool register with calibration due dates.")
            .Operation("Register a tool", "Press New tool.", "Enter number, name, type and life limit.", "Save.", "Use Maintenance, Tool management for life and calibration.")
            .Example("Tool 'DEMO-TQ-01' Torque wrench 40-200 Nm, calibration every 180 days.")
            .Build();
    }
}
