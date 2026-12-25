using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Application.MasterData;
using MES.Domain.MasterData;
using MES.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Spreadsheets.Definitions;

/// <summary>Units of measure. Category and decimal places cannot change after creation, so an update changes name and decimals only.</summary>
internal sealed class UnitOfMeasureImportDefinition(IUomService uomService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    public override string Key => "units-of-measure";
    public override string Title => "Units of measure";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Short unit code, upper case.", true, "SMP-KG"),
        new("Name", "Unit name.", true, "Sample kilogram"),
        new("Category", "One of: " + string.Join(", ", Enum.GetNames<UomCategory>()) + ".", true, "Mass"),
        new("Decimal places", "How many decimals quantities in this unit show (0 to 6).", false, "3"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var units = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => uomService.ListAsync(pageRequest, cancellationToken));
        return units.Select(unit => (IReadOnlyList<string>)Row(
            unit.Code, unit.Name, unit.Category.ToString(), unit.DecimalPlaces.ToString())).ToList();
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.UnitsOfMeasure.AnyAsync(unit => unit.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var request = new UomRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.RequiredEnum<UomCategory>("Category"),
            row.OptionalInteger("Decimal places") ?? 0);
        if (recordExists)
        {
            var existingUnitId = await dbContext.UnitsOfMeasure
                .Where(unit => unit.Code == request.Code)
                .Select(unit => unit.Id)
                .FirstAsync(cancellationToken);
            await uomService.UpdateAsync(existingUnitId, request, cancellationToken);
        }
        else
        {
            await uomService.CreateAsync(request, cancellationToken);
        }
    }
}

internal sealed class ProductFamilyImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    public override string Key => "product-families";
    public override string Title => "Product families";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Family code, upper case.", true, "SMP-SHAFTS"),
        new("Name", "Family name.", true, "Sample drive shafts"),
        new("Description", "Free text.", false, "All drive shafts"),
        new("Industry", "One of: " + string.Join(", ", Enum.GetNames<IndustryType>()) + ".", false, "Automotive"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var families = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => referenceDataService.ListFamiliesAsync(pageRequest, cancellationToken));
        return families.Select(family => (IReadOnlyList<string>)Row(
            family.Code, family.Name, family.Description, family.Industry.ToString())).ToList();
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.ProductFamilies.AnyAsync(family => family.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var request = new ProductFamilyRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Description"),
            row.OptionalEnum<IndustryType>("Industry") ?? IndustryType.General);
        Guid? existingFamilyId = null;
        if (recordExists)
        {
            existingFamilyId = await dbContext.ProductFamilies
                .Where(family => family.Code == request.Code)
                .Select(family => family.Id)
                .FirstAsync(cancellationToken);
        }
        await referenceDataService.SaveFamilyAsync(existingFamilyId, request, cancellationToken);
    }
}

/// <summary>Suppliers and customers share the same columns and service; only the kind differs.</summary>
internal abstract class PartnerImportDefinition(
    PartnerKind partnerKind,
    IReferenceDataService referenceDataService,
    IApplicationDbContext dbContext) : MasterDataImportDefinition
{
    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Partner code, upper case.", true, "SMP-ACME"),
        new("Name", "Company name.", true, "Sample Acme Metals Ltd"),
        new("Contact name", "Contact person.", false, "Jane Doe"),
        new("Email", "Contact e-mail address.", false, "jane@acme.example"),
        new("Phone", "Contact phone number.", false, "+49 30 1234567"),
        new("Country code", "Two-letter ISO 3166 country code.", false, "DE"),
        new("ERP reference", "Number of this partner in the ERP system.", false, "100234"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var partners = await ReadAllPagesAsync(
            search,
            includeInactive,
            pageRequest => referenceDataService.ListPartnersAsync(partnerKind, pageRequest, cancellationToken));
        return partners.Select(partner => (IReadOnlyList<string>)Row(
            partner.Code,
            partner.Name,
            partner.ContactName,
            partner.Email,
            partner.Phone,
            partner.CountryCode,
            partner.ErpReference)).ToList();
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return partnerKind == PartnerKind.Supplier
            ? dbContext.Suppliers.AnyAsync(supplier => supplier.Code == key, cancellationToken)
            : dbContext.Customers.AnyAsync(customer => customer.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var request = new PartnerRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Contact name"),
            row.OptionalText("Email"),
            row.OptionalText("Phone"),
            row.OptionalText("Country code"),
            row.OptionalText("ERP reference"));
        Guid? existingPartnerId = null;
        if (recordExists)
        {
            existingPartnerId = partnerKind == PartnerKind.Supplier
                ? await dbContext.Suppliers.Where(supplier => supplier.Code == request.Code)
                    .Select(supplier => supplier.Id).FirstAsync(cancellationToken)
                : await dbContext.Customers.Where(customer => customer.Code == request.Code)
                    .Select(customer => customer.Id).FirstAsync(cancellationToken);
        }
        await referenceDataService.SavePartnerAsync(partnerKind, existingPartnerId, request, cancellationToken);
    }
}

internal sealed class SupplierImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : PartnerImportDefinition(PartnerKind.Supplier, referenceDataService, dbContext)
{
    public override string Key => "suppliers";
    public override string Title => "Suppliers";
}

internal sealed class CustomerImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : PartnerImportDefinition(PartnerKind.Customer, referenceDataService, dbContext)
{
    public override string Key => "customers";
    public override string Title => "Customers";
}

internal sealed class MaterialImportDefinition(IMaterialService materialService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    private Dictionary<string, Guid> _unitIdsByCode = [];
    private Dictionary<string, Guid> _familyIdsByCode = [];

    public override string Key => "materials";
    public override string Title => "Materials";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Material number, upper case.", true, "SMP-STEEL-10"),
        new("Name", "Material name.", true, "Sample steel bar 10 mm"),
        new("Description", "Free text.", false, "Cold drawn"),
        new("Type", "One of: " + string.Join(", ", Enum.GetNames<MaterialType>()) + ".", true, "RawMaterial"),
        new("Base unit", "Code of an existing unit of measure.", true, "KG"),
        new("Product family", "Code of an existing product family.", false, "SHAFTS"),
        new("Lot controlled", "Yes or No.", false, "Yes"),
        new("Serial controlled", "Yes or No.", false, "No"),
        new("Shelf life days", "Whole number of days.", false, "365"),
        new("ERP reference", "Number of this material in the ERP system.", false, "4711"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var familyCodesById = await dbContext.ProductFamilies.AsNoTracking()
            .ToDictionaryAsync(family => family.Id, family => family.Code, cancellationToken);
        var materials = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => materialService.ListAsync(pageRequest, null, null, cancellationToken));
        return materials.Select(material => (IReadOnlyList<string>)Row(
            material.Code,
            material.Name,
            material.Description,
            material.Type.ToString(),
            material.BaseUomCode,
            material.ProductFamilyId is { } familyId && familyCodesById.TryGetValue(familyId, out var familyCode)
                ? familyCode
                : null,
            YesNo(material.IsLotControlled),
            YesNo(material.IsSerialControlled),
            Whole(material.ShelfLifeDays),
            material.ErpReference)).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _unitIdsByCode = await dbContext.UnitsOfMeasure.AsNoTracking()
            .ToDictionaryAsync(unit => unit.Code, unit => unit.Id, cancellationToken);
        _familyIdsByCode = await dbContext.ProductFamilies.AsNoTracking()
            .ToDictionaryAsync(family => family.Code, family => family.Id, cancellationToken);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>
        {
            ["Base unit"] = ExistingCodeOrFirst(_unitIdsByCode.Keys, "KG"),
            ["Product family"] = "",
        });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.Materials.AnyAsync(material => material.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var unitCode = row.RequiredCode("Base unit");
        if (!_unitIdsByCode.TryGetValue(unitCode, out var baseUnitId))
        {
            throw new Domain.Common.DomainException($"Unknown base unit '{unitCode}'.");
        }
        Guid? familyId = null;
        if (row.OptionalCode("Product family") is { } familyCode)
        {
            familyId = _familyIdsByCode.TryGetValue(familyCode, out var knownFamilyId)
                ? knownFamilyId
                : throw new Domain.Common.DomainException($"Unknown product family '{familyCode}'.");
        }
        var request = new MaterialRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Description"),
            row.RequiredEnum<MaterialType>("Type"),
            baseUnitId,
            familyId,
            row.OptionalBoolean("Lot controlled"),
            row.OptionalBoolean("Serial controlled"),
            row.OptionalInteger("Shelf life days"),
            row.OptionalText("ERP reference"));
        if (recordExists)
        {
            var existingMaterialId = await dbContext.Materials
                .Where(material => material.Code == request.Code)
                .Select(material => material.Id)
                .FirstAsync(cancellationToken);
            await materialService.UpdateAsync(existingMaterialId, request, cancellationToken);
        }
        else
        {
            await materialService.CreateAsync(request, cancellationToken);
        }
    }
}

internal sealed class ProductImportDefinition(IProductService productService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    private Dictionary<string, Guid> _unitIdsByCode = [];
    private Dictionary<string, Guid> _familyIdsByCode = [];
    private Dictionary<string, Guid> _materialIdsByCode = [];

    public override string Key => "products";
    public override string Title => "Products";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Product code, upper case.", true, "SMP-DS-100"),
        new("Name", "Product name.", true, "Sample drive shaft 100"),
        new("Description", "Free text.", false, "Standard drive shaft"),
        new("Product family", "Code of an existing product family.", false, "SHAFTS"),
        new("Base unit", "Code of an existing unit of measure.", true, "PC"),
        new("Material", "Material number that represents this product in inventory.", false, "SMP-STEEL-10"),
        new("Industry", "One of: " + string.Join(", ", Enum.GetNames<IndustryType>()) + ".", false, "Automotive"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var summaries = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => productService.ListAsync(pageRequest, null, cancellationToken));
        var productRecords = await dbContext.Products.AsNoTracking()
            .Where(product => includeInactive || product.IsActive)
            .ToDictionaryAsync(product => product.Code, cancellationToken);
        var unitCodesById = await dbContext.UnitsOfMeasure.AsNoTracking()
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Code, cancellationToken);
        var materialCodesById = await dbContext.Materials.AsNoTracking()
            .ToDictionaryAsync(material => material.Id, material => material.Code, cancellationToken);
        var exportRows = new List<IReadOnlyList<string>>();
        foreach (var summary in summaries)
        {
            if (!productRecords.TryGetValue(summary.Code, out var product))
            {
                continue;
            }
            exportRows.Add(Row(
                product.Code,
                product.Name,
                product.Description,
                summary.ProductFamilyCode,
                unitCodesById.GetValueOrDefault(product.BaseUomId),
                product.MaterialId is { } materialId ? materialCodesById.GetValueOrDefault(materialId) : null,
                product.Industry.ToString()));
        }
        return exportRows;
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _unitIdsByCode = await dbContext.UnitsOfMeasure.AsNoTracking()
            .ToDictionaryAsync(unit => unit.Code, unit => unit.Id, cancellationToken);
        _familyIdsByCode = await dbContext.ProductFamilies.AsNoTracking()
            .ToDictionaryAsync(family => family.Code, family => family.Id, cancellationToken);
        _materialIdsByCode = await dbContext.Materials.AsNoTracking()
            .ToDictionaryAsync(material => material.Code, material => material.Id, cancellationToken);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>
        {
            ["Base unit"] = ExistingCodeOrFirst(_unitIdsByCode.Keys, "PC"),
            ["Product family"] = "",
            ["Material"] = "",
        });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.Products.AnyAsync(product => product.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        var unitCode = row.RequiredCode("Base unit");
        if (!_unitIdsByCode.TryGetValue(unitCode, out var baseUnitId))
        {
            throw new Domain.Common.DomainException($"Unknown base unit '{unitCode}'.");
        }
        Guid? familyId = null;
        if (row.OptionalCode("Product family") is { } familyCode)
        {
            familyId = _familyIdsByCode.TryGetValue(familyCode, out var knownFamilyId)
                ? knownFamilyId
                : throw new Domain.Common.DomainException($"Unknown product family '{familyCode}'.");
        }
        Guid? materialId = null;
        if (row.OptionalCode("Material") is { } materialCode)
        {
            materialId = _materialIdsByCode.TryGetValue(materialCode, out var knownMaterialId)
                ? knownMaterialId
                : throw new Domain.Common.DomainException($"Unknown material '{materialCode}'.");
        }
        var request = new ProductRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Description"),
            familyId,
            baseUnitId,
            materialId,
            row.OptionalEnum<IndustryType>("Industry") ?? IndustryType.General);
        if (recordExists)
        {
            var existingProductId = await dbContext.Products
                .Where(product => product.Code == request.Code)
                .Select(product => product.Id)
                .FirstAsync(cancellationToken);
            await productService.UpdateAsync(existingProductId, request, cancellationToken);
        }
        else
        {
            await productService.CreateAsync(request, cancellationToken);
        }
    }
}

internal sealed class OperatorImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    private Dictionary<string, Guid> _plantIdsByCode = [];

    public override string Key => "operators";
    public override string Title => "Operators";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Employee number", "Unique employee number.", true, "SMP-E1001"),
        new("First name", "First name.", true, "Asha"),
        new("Last name", "Last name.", true, "Rao"),
        new("Plant", "Code of an existing plant.", false, "PLANT1"),
        new("Badge", "Badge number used to sign in at a terminal.", false, "SMP-B-00123"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var plantCodesById = await dbContext.Plants.AsNoTracking()
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var operators = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => referenceDataService.ListOperatorsAsync(pageRequest, cancellationToken));
        return operators.Select(otherOperator => (IReadOnlyList<string>)Row(
            otherOperator.EmployeeNumber,
            otherOperator.FirstName,
            otherOperator.LastName,
            otherOperator.PlantId is { } plantId ? plantCodesById.GetValueOrDefault(plantId) : null,
            otherOperator.BadgeId)).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _plantIdsByCode = await dbContext.Plants.AsNoTracking()
            .ToDictionaryAsync(plant => plant.Code, plant => plant.Id, cancellationToken);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>
        {
            ["Plant"] = "",
        });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.Operators.AnyAsync(otherOperator => otherOperator.EmployeeNumber == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        Guid? plantId = null;
        if (row.OptionalCode("Plant") is { } plantCode)
        {
            plantId = _plantIdsByCode.TryGetValue(plantCode, out var knownPlantId)
                ? knownPlantId
                : throw new Domain.Common.DomainException($"Unknown plant '{plantCode}'.");
        }
        var request = new OperatorRequest(
            row.RequiredCode("Employee number"),
            row.RequiredText("First name"),
            row.RequiredText("Last name"),
            plantId,
            row.OptionalText("Badge"),
            null);
        Guid? existingOperatorId = null;
        if (recordExists)
        {
            existingOperatorId = await dbContext.Operators
                .Where(otherOperator => otherOperator.EmployeeNumber == request.EmployeeNumber)
                .Select(otherOperator => otherOperator.Id)
                .FirstAsync(cancellationToken);
            // Keep the link to a sign-in user when the sheet is updating an existing operator.
            var linkedUserId = await dbContext.Operators
                .Where(otherOperator => otherOperator.Id == existingOperatorId)
                .Select(otherOperator => otherOperator.UserId)
                .FirstAsync(cancellationToken);
            request = request with { UserId = linkedUserId };
        }
        await referenceDataService.SaveOperatorAsync(existingOperatorId, request, cancellationToken);
    }
}

internal sealed class ToolImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    private Dictionary<string, Guid> _plantIdsByCode = [];

    public override string Key => "tools";
    public override string Title => "Tools";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Tool code, upper case.", true, "SMP-TQ-01"),
        new("Name", "Tool name.", true, "Torque wrench 50 Nm"),
        new("Tool type", "Free text such as Wrench or Gauge.", false, "Wrench"),
        new("Serial number", "Manufacturer serial number.", false, "SN-77881"),
        new("Plant", "Code of an existing plant.", false, "PLANT1"),
        new("Calibration due on", "Date as yyyy-mm-dd.", false, "2027-03-31"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var plantCodesById = await dbContext.Plants.AsNoTracking()
            .ToDictionaryAsync(plant => plant.Id, plant => plant.Code, cancellationToken);
        var tools = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => referenceDataService.ListToolsAsync(pageRequest, cancellationToken));
        return tools.Select(tool => (IReadOnlyList<string>)Row(
            tool.Code,
            tool.Name,
            tool.ToolType,
            tool.SerialNumber,
            tool.PlantId is { } plantId ? plantCodesById.GetValueOrDefault(plantId) : null,
            Date(tool.CalibrationDueOn))).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _plantIdsByCode = await dbContext.Plants.AsNoTracking()
            .ToDictionaryAsync(plant => plant.Code, plant => plant.Id, cancellationToken);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>
        {
            ["Plant"] = "",
        });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.Tools.AnyAsync(tool => tool.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        Guid? plantId = null;
        if (row.OptionalCode("Plant") is { } plantCode)
        {
            plantId = _plantIdsByCode.TryGetValue(plantCode, out var knownPlantId)
                ? knownPlantId
                : throw new Domain.Common.DomainException($"Unknown plant '{plantCode}'.");
        }
        var request = new ToolRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Tool type"),
            row.OptionalText("Serial number"),
            plantId,
            row.OptionalDate("Calibration due on"));
        Guid? existingToolId = null;
        if (recordExists)
        {
            existingToolId = await dbContext.Tools
                .Where(tool => tool.Code == request.Code)
                .Select(tool => tool.Id)
                .FirstAsync(cancellationToken);
        }
        await referenceDataService.SaveToolAsync(existingToolId, request, cancellationToken);
    }
}

internal sealed class OperationImportDefinition(IReferenceDataService referenceDataService, IApplicationDbContext dbContext)
    : MasterDataImportDefinition
{
    private Dictionary<string, Guid> _workCenterIdsByCode = [];

    public override string Key => "operations";
    public override string Title => "Operations";

    public override IReadOnlyList<SpreadsheetColumn> Columns { get; } =
    [
        new("Code", "Operation code, upper case.", true, "SMP-OP-WELD"),
        new("Name", "Operation name.", true, "Welding"),
        new("Description", "Free text.", false, "MIG welding of the frame"),
        new("Type", "One of: " + string.Join(", ", Enum.GetNames<OperationType>()) + ".", true, "Processing"),
        new("Setup time seconds", "Setup time per batch in seconds.", false, "300"),
        new("Cycle time seconds", "Cycle time per unit in seconds.", false, "45"),
        new("Default work center", "Code of an existing work center.", false, "WC-WELD"),
        new("Requires quality check", "Yes or No.", false, "Yes"),
    ];

    public override async Task<IReadOnlyList<IReadOnlyList<string>>> ExportRowsAsync(
        string? search, bool includeInactive, CancellationToken cancellationToken)
    {
        var workCenterCodesById = await dbContext.WorkCenters.AsNoTracking()
            .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken);
        var operations = await ReadAllPagesAsync(
            search, includeInactive, pageRequest => referenceDataService.ListOperationsAsync(pageRequest, cancellationToken));
        return operations.Select(operation => (IReadOnlyList<string>)Row(
            operation.Code,
            operation.Name,
            operation.Description,
            operation.Type.ToString(),
            Number(operation.SetupTimeSeconds),
            Number(operation.CycleTimeSeconds),
            operation.DefaultWorkCenterId is { } workCenterId ? workCenterCodesById.GetValueOrDefault(workCenterId) : null,
            YesNo(operation.RequiresQualityCheck))).ToList();
    }

    public override async Task PrepareAsync(CancellationToken cancellationToken)
    {
        _workCenterIdsByCode = await dbContext.WorkCenters.AsNoTracking()
            .ToDictionaryAsync(workCenter => workCenter.Code, workCenter => workCenter.Id, cancellationToken);
    }

    protected override Task<IReadOnlyDictionary<string, string>> SampleOverridesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>
        {
            ["Default work center"] = "",
        });
    }

    public override Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)
    {
        return dbContext.Operations.AnyAsync(operation => operation.Code == key, cancellationToken);
    }

    public override async Task SaveRowAsync(ImportRowValues row, bool recordExists, CancellationToken cancellationToken)
    {
        Guid? workCenterId = null;
        if (row.OptionalCode("Default work center") is { } workCenterCode)
        {
            workCenterId = _workCenterIdsByCode.TryGetValue(workCenterCode, out var knownWorkCenterId)
                ? knownWorkCenterId
                : throw new Domain.Common.DomainException($"Unknown work center '{workCenterCode}'.");
        }
        var request = new OperationRequest(
            row.RequiredCode("Code"),
            row.RequiredText("Name"),
            row.OptionalText("Description"),
            row.RequiredEnum<OperationType>("Type"),
            row.OptionalDecimal("Setup time seconds"),
            row.OptionalDecimal("Cycle time seconds"),
            workCenterId,
            row.OptionalBoolean("Requires quality check"));
        Guid? existingOperationId = null;
        if (recordExists)
        {
            existingOperationId = await dbContext.Operations
                .Where(operation => operation.Code == request.Code)
                .Select(operation => operation.Id)
                .FirstAsync(cancellationToken);
        }
        await referenceDataService.SaveOperationAsync(existingOperationId, request, cancellationToken);
    }
}
