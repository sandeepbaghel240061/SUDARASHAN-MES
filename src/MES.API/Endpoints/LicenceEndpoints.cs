using MES.Licensing;

namespace MES.API.Endpoints;

public static class LicenceEndpoints
{
    /// <summary>What the licence allows. Any signed-in user can read it (the portal and tools show the licence banner).</summary>
    public static RouteGroupBuilder MapLicenceEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/licence").WithTags("Licence");
        group
            .MapGet(
                "/",
                (ILicenceProvider licenceProvider) =>
                {
                    var status = licenceProvider.Current;
                    return new
                    {
                        state = status.State.ToString(),
                        mode = status.Mode.ToString(),
                        title = status.Title,
                        message = status.Message,
                        licenceProblem = status.LicenceProblem,
                        customerName = status.CustomerName,
                        licenceId = status.LicenceId,
                        licenceType = status.LicenceType?.ToString(),
                        validFromUtc = status.ValidFromUtc,
                        validUntilUtc = status.ValidUntilUtc,
                        daysLeft = status.DaysLeft,
                        installationId = status.InstallationId,
                        limits = status.Limits,
                        features = LicenceFeatures.All.Select(feature => new
                        {
                            code = feature.Code,
                            name = feature.Name,
                            group = feature.Group,
                            isCore = feature.IsCore,
                            isLicensed = status.IsLicensedFor(feature),
                        }),
                    };
                })
            .WithSummary("The licence status: who it is for, until when, which modules are licensed and the limits. Licences are loaded in the Configuration Manager.");
        return api;
    }
}
