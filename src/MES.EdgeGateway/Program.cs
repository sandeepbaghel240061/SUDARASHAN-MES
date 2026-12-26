using MES.Configuration;
using MES.EdgeGateway;
using MES.EdgeGateway.Integrator;
using Microsoft.Extensions.Options;
using MES.MachineIntegration;

// MES edge gateway: an independent .NET worker installed near the machines. It talks to the machines with their own
// protocols, buffers everything on disk and forwards it to the MES over HTTPS. Run it as a Windows service
// or a systemd service.
var builder = Host.CreateApplicationBuilder(args);

// Settings saved by the Configuration Manager on this computer; environment variables and the command line still win.
builder.Configuration.AddMesSharedConfiguration();

builder.Services.Configure<EdgeGatewayOptions>(builder.Configuration.GetSection(EdgeGatewayOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMesMachineDrivers();
builder.Services.AddSingleton<SampleBuffer>();
builder.Services.AddSingleton<GatewayCommandLedger>();
builder.Services.AddSingleton<IntegratorStore>();
builder.Services.AddSingleton<EdgeWriteDispatcher>();
builder.Services.AddSingleton<EdgeIntegratorEngine>(services =>
{
    var gatewayOptions = services.GetRequiredService<IOptions<EdgeGatewayOptions>>().Value;
    return new EdgeIntegratorEngine(
        services.GetRequiredService<IntegratorStore>(),
        services.GetRequiredService<EdgeWriteDispatcher>(),
        gatewayOptions.Integrator,
        gatewayOptions.DataDirectory,
        services.GetRequiredService<TimeProvider>(),
        services.GetRequiredService<ILoggerFactory>().CreateLogger("MES.EdgeGateway.Integrator"));
});
builder.Services.AddHttpClient<IMesServerClient, MesServerClient>();
builder.Services.AddHostedService<EdgeGatewayWorker>();

var host = builder.Build();
host.Run();
