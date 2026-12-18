using MES.EdgeGateway;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<PlaceholderWorker>();

var host = builder.Build();
host.Run();
