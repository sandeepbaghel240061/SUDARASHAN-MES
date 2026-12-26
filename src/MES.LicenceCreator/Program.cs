using MES.LicenceCreator.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

var storage = CreatorStorage.FromEnvironment();
builder.Services.AddSingleton(storage);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AuthorityKeyService>();
builder.Services.AddSingleton<CustomerRegistry>();
builder.Services.AddSingleton<LicenceIssuer>();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.Use(async (httpContext, next) =>
{
    httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
    httpContext.Response.Headers["X-Frame-Options"] = "DENY";
    httpContext.Response.Headers["Referrer-Policy"] = "no-referrer";
    httpContext.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'; form-action 'self'";
    await next();
});

// Licences are signed here: answer only this computer unless the supplier allows more.
var allowRemoteAccess = app.Configuration.GetValue("LicenceCreator:AllowRemoteAccess", false);
app.UseMiddleware<LocalAccessMiddleware>(allowRemoteAccess);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHelpPages(MES.Shared.Help.HelpApplication.LicenceCreator);

// Download of an issued licence file or of the public key of the authority.
app.MapGet("/download/licence/{licenceId}", (string licenceId, LicenceIssuer issuer) =>
{
    var text = issuer.ReadFile(licenceId);
    return text is null
        ? Results.NotFound()
        : Results.File(System.Text.Encoding.UTF8.GetBytes(text), "application/octet-stream", licenceId + ".meslicence");
});
app.MapGet("/download/authority", (AuthorityKeyService authority) =>
{
    return authority.HasKeyPair
        ? Results.File(System.Text.Encoding.UTF8.GetBytes(authority.PublicKeyPem), "application/x-pem-file", "licence-authority.pem")
        : Results.NotFound();
});

app.MapRazorComponents<MES.LicenceCreator.Components.App>().AddInteractiveServerRenderMode();
app.Run();

/// <summary>Entry point class, public so that tests can start the application.</summary>
public partial class Program;
