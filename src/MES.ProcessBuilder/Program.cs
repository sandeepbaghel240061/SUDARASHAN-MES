using MES.ProcessBuilder.Components;
using MES.ProcessBuilder.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

// One session per browser tab (circuit): who is signed in and the access token of the MES API.
builder.Services.AddSingleton<CollaborationHub>();
builder.Services.AddScoped<BuilderSession>();
builder.Services.AddScoped<MesApiClient>();
builder.Services.AddHttpClient(
    MesApiClient.HttpClientName,
    (serviceProvider, httpClient) =>
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var baseUrl = configuration["MesApi:BaseUrl"]
            ?? throw new InvalidOperationException("Set MesApi:BaseUrl to the address of the MES API.");
        httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        httpClient.Timeout = TimeSpan.FromSeconds(60);
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
