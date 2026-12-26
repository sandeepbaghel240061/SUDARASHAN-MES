using MES.Application.Abstractions;
using MES.Application.Audit;
using MES.Application.Configuration;
using MES.Application.MasterData;
using MES.Application.Organization;
using MES.Application.Spreadsheets;
using MES.Application.Spreadsheets.Definitions;
using MES.Application.SystemInfo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMesApplication(this IServiceCollection services)
    {
        services.AddOptions<SpreadsheetOptions>();
        services.AddOptions<ESignatureOptions>();
        services.AddScoped<IRecordSigner, RecordSigner>();
        services.AddScoped<IAccessGuard, AccessGuard>();
        // Hosts that use licensing replace this with the real gate (AddMesLicenceLimitGate); without it nothing is limited.
        services.TryAddScoped<MES.Application.Licensing.ILicenceLimitGate, MES.Application.Licensing.NoLicenceLimitGate>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IConfigurationService, ConfigurationService>();
        services.AddScoped<IUomService, UomService>();
        services.AddScoped<IReferenceDataService, ReferenceDataService>();
        services.AddScoped<IMaterialService, MaterialService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        services.AddScoped<IOrganizationWorkbook, OrganizationWorkbook>();
        services.AddScoped<IExcelImportService, ExcelImportService>();
        // One definition per list that can be imported and exported with Excel. Modules add their own the same way.
        services.AddScoped<IExcelImportDefinition, UnitOfMeasureImportDefinition>();
        services.AddScoped<IExcelImportDefinition, ProductFamilyImportDefinition>();
        services.AddScoped<IExcelImportDefinition, SupplierImportDefinition>();
        services.AddScoped<IExcelImportDefinition, CustomerImportDefinition>();
        services.AddScoped<IExcelImportDefinition, MaterialImportDefinition>();
        services.AddScoped<IExcelImportDefinition, ProductImportDefinition>();
        services.AddScoped<IExcelImportDefinition, OperatorImportDefinition>();
        services.AddScoped<IExcelImportDefinition, ToolImportDefinition>();
        services.AddScoped<IExcelImportDefinition, OperationImportDefinition>();
        services.AddScoped<IExcelImportDefinition, CompanyImportDefinition>();
        services.AddScoped<IExcelImportDefinition, BusinessUnitImportDefinition>();
        services.AddScoped<IExcelImportDefinition, PlantImportDefinition>();
        services.AddScoped<IExcelImportDefinition, FactoryImportDefinition>();
        services.AddScoped<IExcelImportDefinition, DepartmentImportDefinition>();
        services.AddScoped<IExcelImportDefinition, ProductionAreaImportDefinition>();
        services.AddScoped<IExcelImportDefinition, ProductionLineImportDefinition>();
        services.AddScoped<IExcelImportDefinition, WorkstationImportDefinition>();
        services.AddScoped<IExcelImportDefinition, WorkCenterImportDefinition>();
        services.AddScoped<IExcelImportDefinition, MachineImportDefinition>();
        services.AddScoped<IExcelImportDefinition, WarehouseImportDefinition>();
        services.AddScoped<IExcelImportDefinition, StorageLocationImportDefinition>();
        services.AddScoped<ISystemService, SystemService>();
        // Replaced by the inventory module (MES.Warehouse) when it is registered.
        services.TryAddScoped<IOrderMaterialPosting, NoOrderMaterialPosting>();
        // Replaced by the quality module (MES.Quality) when it is registered.
        services.TryAddScoped<IQualityInspectionRequests, NoQualityInspectionRequests>();
        services.TryAddScoped<IOperationQualityGate, NoOperationQualityGate>();
        // Replaced by the inventory module (MES.Warehouse) when it is registered.
        services.TryAddScoped<ISparePartStock, NoSparePartStock>();
        services.TryAddScoped<IDispensedLotStock, NoDispensedLotStock>();
        services.TryAddScoped<IFinishedGoodsStock, NoFinishedGoodsStock>();
        // Replaced by the rule engine (MES.RuleEngine), the workflow engine (MES.ProcessEngine) and the quality
        // module (MES.Quality) when they are registered.
        services.TryAddScoped<IBusinessRuleGate, NoBusinessRuleGate>();
        services.TryAddScoped<IProcessLauncher, NoProcessLauncher>();
        services.TryAddScoped<IDeviationReporter, NoDeviationReporter>();
        services.TryAddScoped<IOutboundEventPublisher, NoOutboundEventPublisher>();
        // Replaced by the reason code module (MES.ReasonCodes) and the quality module (MES.Quality) when registered.
        services.TryAddScoped<IReasonCodeRecorder, NoReasonCodeRecorder>();
        services.TryAddScoped<IReasonQualityActions, NoReasonQualityActions>();
        // Replaced by the serialization module (MES.Serialization) when registered.
        services.TryAddScoped<ISerialNumberAllocator, OrderPrefixSerialNumberAllocator>();
        services.TryAddScoped<IDefectGranularityResolver, NoDefectGranularityResolver>();
        // Replaced by the rework module (MES.Rework) when registered.
        services.TryAddScoped<IUnitBookingGate, NoUnitBookingGate>();
        return services;
    }
}
