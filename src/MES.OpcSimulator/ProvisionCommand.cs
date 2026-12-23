using MES.OpcSimulator.Provisioning;

namespace MES.OpcSimulator;

/// <summary>
/// The "provision" command: sets up the Machine Integrator demo in a running MES.
/// Options: --api (MES API URL), --user, --password (or environment variable MES_ADMIN_PASSWORD), --opc-endpoint
/// (what the edge gateway connects to), --work-center, --issue-key (replace the gateway key even if the gateway
/// exists), --key-file (write the gateway key there), --release-user / --release-password (a second person who
/// releases the demo process), --auto-release (create a short-lived second user "sim.releaser" that releases the
/// demo process and is deactivated again; for development setups), --confirm-simulation (required: this creates simulated machines).
/// </summary>
public static class ProvisionCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        var apiUrl = "http://localhost:8081";
        var userName = "admin";
        var password = Environment.GetEnvironmentVariable("MES_ADMIN_PASSWORD");
        string? releaseUser = null;
        var releasePassword = Environment.GetEnvironmentVariable("MES_RELEASE_PASSWORD");
        string? keyFile = null;
        var issueKey = false;
        var confirmed = false;
        var autoRelease = false;
        var settings = new OpcDemoSettings();

        for (var argumentIndex = 0; argumentIndex < args.Length; argumentIndex++)
        {
            switch (args[argumentIndex])
            {
                case "--api" when argumentIndex + 1 < args.Length:
                    apiUrl = args[++argumentIndex];
                    break;
                case "--user" when argumentIndex + 1 < args.Length:
                    userName = args[++argumentIndex];
                    break;
                case "--password" when argumentIndex + 1 < args.Length:
                    password = args[++argumentIndex];
                    break;
                case "--opc-endpoint" when argumentIndex + 1 < args.Length:
                    settings.OpcEndpoint = args[++argumentIndex];
                    break;
                case "--work-center" when argumentIndex + 1 < args.Length:
                    settings.WorkCenterCode = args[++argumentIndex];
                    break;
                case "--key-file" when argumentIndex + 1 < args.Length:
                    keyFile = args[++argumentIndex];
                    break;
                case "--release-user" when argumentIndex + 1 < args.Length:
                    releaseUser = args[++argumentIndex];
                    break;
                case "--release-password" when argumentIndex + 1 < args.Length:
                    releasePassword = args[++argumentIndex];
                    break;
                case "--auto-release":
                    autoRelease = true;
                    break;
                case "--issue-key":
                    issueKey = true;
                    break;
                case "--confirm-simulation":
                    confirmed = true;
                    break;
            }
        }

        if (!confirmed)
        {
            Console.Error.WriteLine(
                "This creates a simulated machine, gateway, connection and action groups in the MES at "
                + apiUrl + ". Do not do this in a production MES. Add --confirm-simulation to continue.");
            return 2;
        }
        if (string.IsNullOrEmpty(password))
        {
            Console.Error.WriteLine("Give the password with --password or the environment variable MES_ADMIN_PASSWORD.");
            return 2;
        }

        using var httpClient = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(60) };
        var api = new MesApiClient(httpClient);
        await api.LoginAsync(userName, password, CancellationToken.None);

        HttpClient? releaseHttpClient = null;
        MesApiClient? releaseApi = null;
        if (!string.IsNullOrEmpty(releaseUser) && !string.IsNullOrEmpty(releasePassword))
        {
            releaseHttpClient = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(60) };
            releaseApi = new MesApiClient(releaseHttpClient);
            await releaseApi.LoginAsync(releaseUser, releasePassword, CancellationToken.None);
        }

        Guid? temporaryUserId = null;
        if (autoRelease && releaseApi is null)
        {
            // The four-eyes rule forbids the designer from releasing, so a second person is needed for a moment.
            var temporaryPassword = "Sim#" + Guid.NewGuid().ToString("N");
            var (created, message) = await api.TryPostAsync(
                "/api/v1/users",
                new
                {
                    userName = "sim.releaser",
                    email = "sim.releaser@example.invalid",
                    displayName = "Simulation process releaser",
                    password = temporaryPassword,
                    roles = new[] { "ProcessEngineer" },
                    mustChangePassword = false,
                },
                CancellationToken.None);
            if (created)
            {
                using var createdUser = System.Text.Json.JsonDocument.Parse(message[(message.IndexOf(' ') + 1)..]);
                temporaryUserId = createdUser.RootElement.GetProperty("id").GetGuid();
                releaseHttpClient = new HttpClient { BaseAddress = new Uri(apiUrl), Timeout = TimeSpan.FromSeconds(60) };
                releaseApi = new MesApiClient(releaseHttpClient);
                await releaseApi.LoginAsync("sim.releaser", temporaryPassword, CancellationToken.None);
            }
            else
            {
                Console.WriteLine("The release user could not be created (it may exist already): " + message);
            }
        }

        try
        {
            var provisioner = new OpcDemoProvisioner(api, settings);
            var result = await provisioner.ProvisionAsync(issueKey, releaseApi, CancellationToken.None);
            foreach (var message in result.Messages)
            {
                Console.WriteLine(message);
            }
            if (!string.IsNullOrEmpty(result.GatewayKey))
            {
                if (!string.IsNullOrEmpty(keyFile))
                {
                    await File.WriteAllTextAsync(keyFile, result.GatewayKey);
                    Console.WriteLine($"Gateway key written to {keyFile}. Keep it secret.");
                }
                else
                {
                    Console.WriteLine("Gateway key (shown once, keep it secret): " + result.GatewayKey);
                }
            }
            return 0;
        }
        finally
        {
            if (temporaryUserId.HasValue)
            {
                await api.TryPostAsync($"/api/v1/users/{temporaryUserId}/deactivate", null, CancellationToken.None);
            }
            releaseHttpClient?.Dispose();
        }
    }
}
