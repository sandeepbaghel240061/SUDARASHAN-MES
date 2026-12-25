using MES.Application.Abstractions;
using MES.ProcessEngine.Activities;
using MES.ProcessEngine.Engine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.ProcessEngine;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the workflow engine: the activity library with the built-in activities, process design, execution
    /// and background housekeeping services. Configure <see cref="ProcessEngineOptions"/> in the host. Custom
    /// activities are added with <see cref="AddProcessActivity{TActivity}"/>.
    /// </summary>
    public static IServiceCollection AddMesProcessEngine(this IServiceCollection services)
    {
        AddBuiltInActivities(services);
        services.AddHttpClient(ApiRequestActivity.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<ActivityLibrary>();
        services.AddScoped<ProcessRuntime>();
        services.Replace(ServiceDescriptor.Scoped<IProcessLauncher>(serviceProvider => serviceProvider.GetRequiredService<ProcessRuntime>()));
        services.AddScoped<IProcessDesignService, ProcessDesignService>();
        services.AddScoped<IProcessLibraryService, ProcessLibraryService>();
        services.AddScoped<MES.ProcessEngine.Custom.CustomRuntime>();
        services.AddScoped<MES.ProcessEngine.Custom.ICustomItemService, MES.ProcessEngine.Custom.CustomItemService>();
        services.AddScoped<MES.ProcessEngine.Custom.Projects.IProjectService, MES.ProcessEngine.Custom.Projects.ProjectService>();
        services.AddScoped<MES.Application.Abstractions.IDemoDataContributor, MES.ProcessEngine.Custom.Projects.ProjectDemoContributor>();
        services.AddScoped<IProcessExecutionService, ProcessExecutionService>();
        services.AddScoped<IProcessHousekeeping, ProcessHousekeeping>();
        return services;
    }

    /// <summary>Registers a custom activity written with the activity SDK; it appears in the designer's palette.</summary>
    public static IServiceCollection AddProcessActivity<TActivity>(this IServiceCollection services)
        where TActivity : class, IProcessActivity
    {
        services.AddScoped<IProcessActivity, TActivity>();
        return services;
    }

    /// <summary>Runs the workflow housekeeping (timers, schedules, escalation, archiving) in this host.</summary>
    public static IServiceCollection AddMesProcessEngineHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<ProcessHousekeepingService>();
        }
        return services;
    }

    private static void AddBuiltInActivities(IServiceCollection services)
    {
        services.AddScoped<IProcessActivity, SetVariablesActivity>();
        services.AddScoped<IProcessActivity, ConditionActivity>();
        services.AddScoped<IProcessActivity, DelayActivity>();
        services.AddScoped<IProcessActivity, TimerActivity>();
        services.AddScoped<IProcessActivity, WaitForEventActivity>();
        services.AddScoped<IProcessActivity, SubprocessActivity>();
        services.AddScoped<IProcessActivity, ApprovalActivity>();
        services.AddScoped<IProcessActivity, OperationActivity>();
        services.AddScoped<IProcessActivity, UserInputActivity>();
        services.AddScoped<IProcessActivity, BarcodeScanActivity>();
        services.AddScoped<IProcessActivity, QrScanActivity>();
        services.AddScoped<IProcessActivity, RfidScanActivity>();
        services.AddScoped<IProcessActivity, OperatorAuthenticationActivity>();
        services.AddScoped<IProcessActivity, ProductValidationActivity>();
        services.AddScoped<IProcessActivity, WorkOrderValidationActivity>();
        services.AddScoped<IProcessActivity, MaterialVerificationActivity>();
        services.AddScoped<IProcessActivity, MaterialConsumptionActivity>();
        services.AddScoped<IProcessActivity, QualityInspectionActivity>();
        services.AddScoped<IProcessActivity, NotificationActivity>();
        services.AddScoped<IProcessActivity, RuleEvaluationActivity>();
        services.AddScoped<IProcessActivity, PlcCommunicationActivity>();
        services.AddScoped<IProcessActivity, MachineOperationActivity>();
        services.AddScoped<IProcessActivity, MachineHandshakeActivity>();
        services.AddScoped<IProcessActivity, ApiRequestActivity>();
        services.AddScoped<IProcessActivity, PythonServiceActivity>();
        services.AddScoped<IProcessActivity, MES.ProcessEngine.Custom.CustomOperationActivity>();
    }
}
