using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MES.IntegrationTests;

/// <summary>End-to-end checks of the Global Process Manager (projects, packages, deployment, rollback, approval) through the REST API.</summary>
[Collection(nameof(ApiCollection))]
public class DeploymentApiTests(MesApiFactory factory)
{
    private const string Deployment = "/api/v1/deployment";
    private const string Processes = "/api/v1/processes";
    private const string Rules = "/api/v1/rules";

    private static async Task<JsonElement> Ok(Task<HttpResponseMessage> call)
    {
        var response = await call;
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{(int)response.StatusCode} {response.RequestMessage?.Method} {response.RequestMessage?.RequestUri}: {await response.Content.ReadAsStringAsync()}");
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.JsonAsync();
    }

    private static async Task ReleaseProcessAsync(HttpClient designer, HttpClient releaser, string code)
    {
        var created = await Ok(designer.PostJsonAsync($"{Processes}/definitions", new { code, name = $"Process {code}" }));
        await Ok(designer.PutJsonAsync(
            $"{Processes}/definitions/{code}/graph",
            new { graphJson = EmptyGraph(), definitionVersion = created.GetProperty("version").GetGuid() }));
        await Ok(releaser.PostJsonAsync($"{Processes}/definitions/{code}/versions/1/release", new { releaseNote = "first" }));
    }

    private static string EmptyGraph()
    {
        return JsonSerializer.Serialize(new
        {
            nodes = new object[]
            {
                new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                new { id = "end", type = "end", name = "End", x = 460, y = 60 },
            },
            edges = new object[] { new { id = "e1", from = "start", to = "end", order = 1 } },
            variables = Array.Empty<object>(),
        });
    }

    private static object RuleBody(string code, string message, string? target = null) => new
    {
        code,
        name = $"Rule {code}",
        triggerPoint = "production.operation.complete",
        conditionExpression = "machine.status = \"Down\"",
        action = target is null ? "Block" : "StartProcess",
        message,
        actionTarget = target,
        priority = 10,
    };

    private static async Task<JsonElement> LatestActionAsync(HttpClient client, string projectCode)
    {
        var page = await Ok(client.GetAsync($"{Deployment}/actions?projectCode={projectCode}&pageSize=50"));
        return page.GetProperty("items")[0];
    }

    [Fact]
    public async Task A_project_is_packaged_deployed_kept_safe_from_local_changes_redeployed_and_rolled_back()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "gpm.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpm.releaser", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpm.operator", "Operator");
        var engineer = await factory.LoginAsync("gpm.engineer", TestUsers.Password);
        var releaser = await factory.LoginAsync("gpm.releaser", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("gpm.operator", TestUsers.Password);

        await ReleaseProcessAsync(engineer, releaser, "GPM-DEVIATION");
        await Ok(engineer.PostJsonAsync(Rules, RuleBody("GPM-RULE", "version 1", "GPM-DEVIATION")));
        await Ok(releaser.PostAsync($"{Rules}/GPM-RULE/activate", null));

        // ---- project: an operator cannot design; adding a rule adds the process it starts ---------------
        (await operatorClient.PostJsonAsync($"{Deployment}/projects", new { code = "GPM-LINE", name = "Line" })).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        var project = await Ok(engineer.PostJsonAsync($"{Deployment}/projects", new { code = "GPM-LINE", name = "Line 3", folderPath = "Release 1/Assembly" }));
        var projectId = project.GetProperty("id").GetGuid();
        (await engineer.PostJsonAsync($"{Deployment}/projects", new { code = "GPM-LINE", name = "Again" })).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var withRule = await Ok(engineer.PostJsonAsync($"{Deployment}/projects/{projectId}/items", new { kind = "BusinessRule", code = "GPM-RULE" }));
        var items = withRule.GetProperty("items").EnumerateArray().ToList();
        items.Count.ShouldBe(2);
        items.Single(item => item.GetProperty("code").GetString() == "GPM-DEVIATION").GetProperty("isAutomaticDependency").GetBoolean().ShouldBeTrue();
        (await engineer.PostJsonAsync($"{Deployment}/projects/{projectId}/items", new { kind = "BusinessRule", code = "NO-SUCH-RULE" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        var changes = await Ok(engineer.GetAsync($"{Deployment}/projects/{projectId}/changes"));
        changes.EnumerateArray().ShouldAllBe(change => change.GetProperty("change").GetString() == "New");

        // ---- packages: changes are counted from a complete package ------------------------------------
        (await engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "LatestChanges" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        var firstPackage = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "Everything", caseReference = "CR-1" }));
        firstPackage.GetProperty("buildNumber").GetInt32().ShouldBe(1);
        firstPackage.GetProperty("items").GetArrayLength().ShouldBe(2);
        (await engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "LatestChanges" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Deploying on this system changes nothing (same content) but records the build.
        var firstDeployment = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/deploy",
            new { packageId = firstPackage.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true }));
        firstDeployment.GetProperty("status").GetString().ShouldBe("Succeeded");
        firstDeployment.GetProperty("results").EnumerateArray().ShouldAllBe(result => result.GetProperty("outcome").GetString() == "Unchanged");
        var landscape = await Ok(engineer.GetAsync($"{Deployment}/landscape"));
        var row = landscape.GetProperty("rows").EnumerateArray().Single(candidate => candidate.GetProperty("projectCode").GetString() == "GPM-LINE");
        var localCode = landscape.GetProperty("environments").EnumerateArray()
            .Single(environment => environment.GetProperty("isLocal").GetBoolean()).GetProperty("code").GetString();
        row.GetProperty("cells").EnumerateArray()
            .Single(cell => cell.GetProperty("environmentCode").GetString() == localCode)
            .GetProperty("state").GetString().ShouldBe("UpToDate");

        // ---- change the rule at the "source", package the change --------------------------------------
        await Ok(engineer.PutJsonAsync($"{Rules}/GPM-RULE", RuleBody("GPM-RULE", "version 2", "GPM-DEVIATION")));
        await Ok(releaser.PostAsync($"{Rules}/GPM-RULE/activate", null));
        var changesAfterEdit = (await Ok(engineer.GetAsync($"{Deployment}/projects/{projectId}/changes"))).EnumerateArray().ToList();
        changesAfterEdit.Single(change => change.GetProperty("code").GetString() == "GPM-RULE").GetProperty("change").GetString().ShouldBe("Changed");
        changesAfterEdit.Single(change => change.GetProperty("code").GetString() == "GPM-DEVIATION").GetProperty("change").GetString().ShouldBe("Unchanged");
        var secondPackage = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "LatestChanges" }));
        secondPackage.GetProperty("buildNumber").GetInt32().ShouldBe(2);
        secondPackage.GetProperty("items").GetArrayLength().ShouldBe(1);
        secondPackage.GetProperty("dependencies")[0].GetProperty("buildNumber").GetInt32().ShouldBe(1);

        // Somebody edits the rule on this system again: a local override.
        await Ok(engineer.PutJsonAsync($"{Rules}/GPM-RULE", RuleBody("GPM-RULE", "local edit", "GPM-DEVIATION")));
        await Ok(releaser.PostAsync($"{Rules}/GPM-RULE/activate", null));
        var overrides = await Ok(engineer.GetAsync($"{Deployment}/local-overrides"));
        overrides.EnumerateArray().Select(entry => entry.GetProperty("code").GetString()).ShouldContain("GPM-RULE");
        var comparison = await Ok(engineer.GetAsync($"{Deployment}/packages/{secondPackage.GetProperty("id").GetGuid()}/compare"));
        comparison.GetProperty("items")[0].GetProperty("relation").GetString().ShouldBe("LocallyChanged");

        // The deployment leaves the locally changed rule alone.
        var skipped = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/deploy",
            new { packageId = secondPackage.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true }));
        skipped.GetProperty("status").GetString().ShouldBe("Succeeded");
        skipped.GetProperty("results")[0].GetProperty("outcome").GetString().ShouldBe("Skipped");
        (await Ok(engineer.GetAsync($"{Rules}/GPM-RULE"))).GetProperty("message").GetString().ShouldBe("local edit");

        // Redeploy with "overwrite local changes" replaces it; a rule that was active stays active.
        var redeployed = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/{skipped.GetProperty("id").GetGuid()}/redeploy",
            new { reprocessSucceededItems = false, overwriteLocalChanges = true }));
        redeployed.GetProperty("status").GetString().ShouldBe("Succeeded");
        redeployed.GetProperty("results")[0].GetProperty("outcome").GetString().ShouldBe("Updated");
        var ruleAfterRedeploy = await Ok(engineer.GetAsync($"{Rules}/GPM-RULE"));
        ruleAfterRedeploy.GetProperty("message").GetString().ShouldBe("version 2");
        ruleAfterRedeploy.GetProperty("status").GetString().ShouldBe("Active");
        (await Ok(engineer.GetAsync($"{Deployment}/local-overrides"))).EnumerateArray()
            .Select(entry => entry.GetProperty("code").GetString()).ShouldNotContain("GPM-RULE");

        // An older build over a newer one is refused unless allowed.
        (await engineer.PostJsonAsync(
            $"{Deployment}/actions/deploy",
            new { packageId = firstPackage.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // ---- rollback puts the earlier content back --------------------------------------------------
        var rollback = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/{redeployed.GetProperty("id").GetGuid()}/rollback",
            new { reason = "Wrong version" }));
        rollback.GetProperty("status").GetString().ShouldBe("Succeeded");
        rollback.GetProperty("results")[0].GetProperty("outcome").GetString().ShouldBe("Restored");
        var ruleAfterRollback = await Ok(engineer.GetAsync($"{Rules}/GPM-RULE"));
        ruleAfterRollback.GetProperty("message").GetString().ShouldBe("local edit");
        ruleAfterRollback.GetProperty("status").GetString().ShouldBe("Active");
        (await Ok(engineer.GetAsync($"{Deployment}/actions/{redeployed.GetProperty("id").GetGuid()}"))).GetProperty("status").GetString().ShouldBe("RolledBack");
        (await engineer.PostJsonAsync(
            $"{Deployment}/actions/{redeployed.GetProperty("id").GetGuid()}/rollback",
            new { reason = "Again" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var dashboard = await Ok(engineer.GetAsync($"{Deployment}/dashboard"));
        dashboard.GetProperty("packageCount").GetInt32().ShouldBeGreaterThanOrEqualTo(2);
        (await LatestActionAsync(engineer, "GPM-LINE")).GetProperty("type").GetString().ShouldBe("Rollback");
    }

    [Fact]
    public async Task A_deployment_that_needs_approval_waits_for_a_second_person_with_a_password()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "gpmap.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpmap.releaser", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpmap.manager", "PlantManager");
        var engineer = await factory.LoginAsync("gpmap.engineer", TestUsers.Password);
        var releaser = await factory.LoginAsync("gpmap.releaser", TestUsers.Password);
        var manager = await factory.LoginAsync("gpmap.manager", TestUsers.Password);

        await ReleaseProcessAsync(engineer, releaser, "GPMAP-P1");
        var project = await Ok(engineer.PostJsonAsync($"{Deployment}/projects", new { code = "GPMAP-PRJ", name = "Approval project" }));
        var projectId = project.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync($"{Deployment}/projects/{projectId}/items", new { kind = "ProcessDefinition", code = "GPMAP-P1" }));
        var package = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "Everything" }));
        var packageId = package.GetProperty("id").GetGuid();

        // Switch on approval for this system.
        var environments = (await Ok(admin.GetAsync($"{Deployment}/environments"))).EnumerateArray().ToList();
        var local = environments.Single(environment => environment.GetProperty("isLocal").GetBoolean());
        await Ok(admin.PutJsonAsync($"{Deployment}/environments/{local.GetProperty("id").GetGuid()}", new
        {
            code = local.GetProperty("code").GetString(),
            name = local.GetProperty("name").GetString(),
            kind = "Production",
            isPrimary = true,
            requiresApproval = true,
        }));
        try
        {
            var pending = await Ok(engineer.PostJsonAsync(
                $"{Deployment}/actions/deploy",
                new { packageId, environmentCode = "LOCAL", withDependencies = true }));
            pending.GetProperty("status").GetString().ShouldBe("PendingApproval");
            var actionId = pending.GetProperty("id").GetGuid();

            (await engineer.PostJsonAsync($"{Deployment}/actions/{actionId}/approve", new { password = TestUsers.Password })).StatusCode
                .ShouldBe(HttpStatusCode.Forbidden);
            (await manager.PostJsonAsync($"{Deployment}/actions/{actionId}/approve", new { password = "wrong" })).StatusCode
                .ShouldBe(HttpStatusCode.BadRequest);
            var approved = await Ok(manager.PostJsonAsync($"{Deployment}/actions/{actionId}/approve", new { password = TestUsers.Password, comment = "Checked" }));
            approved.GetProperty("status").GetString().ShouldBe("Succeeded");
            approved.GetProperty("decidedBy").GetString().ShouldBe("gpmap.manager");

            // The requester cannot approve their own request; a rejection needs a reason and leaves everything as it was.
            var itemId = (await Ok(engineer.GetAsync($"{Deployment}/projects/{projectId}"))).GetProperty("items")[0].GetProperty("id").GetGuid();
            var selectionPackage = await Ok(engineer.PostJsonAsync(
                $"{Deployment}/packages/generate",
                new { projectId, method = "FromSelection", selectedItemIds = new[] { itemId } }));
            var ownRequest = await Ok(admin.PostJsonAsync(
                $"{Deployment}/actions/deploy",
                new { packageId = selectionPackage.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true }));
            ownRequest.GetProperty("status").GetString().ShouldBe("PendingApproval");
            var ownRequestId = ownRequest.GetProperty("id").GetGuid();
            (await admin.PostJsonAsync($"{Deployment}/actions/{ownRequestId}/approve", new { password = MesApiFactory.AdminPassword })).StatusCode
                .ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await manager.PostJsonAsync($"{Deployment}/actions/{ownRequestId}/reject", new { password = TestUsers.Password, reason = "" })).StatusCode
                .ShouldBeOneOf(HttpStatusCode.UnprocessableEntity, HttpStatusCode.BadRequest);
            var rejected = await Ok(manager.PostJsonAsync(
                $"{Deployment}/actions/{ownRequestId}/reject",
                new { password = TestUsers.Password, reason = "Not during the shift" }));
            rejected.GetProperty("status").GetString().ShouldBe("Rejected");

            // A waiting action can be cancelled by someone who may deploy.
            var toCancel = await Ok(admin.PostJsonAsync(
                $"{Deployment}/actions/deploy",
                new { packageId = selectionPackage.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true }));
            (await Ok(admin.PostAsync($"{Deployment}/actions/{toCancel.GetProperty("id").GetGuid()}/cancel", null)))
                .GetProperty("status").GetString().ShouldBe("Cancelled");
        }
        finally
        {
            await Ok(admin.PutJsonAsync($"{Deployment}/environments/{local.GetProperty("id").GetGuid()}", new
            {
                code = local.GetProperty("code").GetString(),
                name = local.GetProperty("name").GetString(),
                kind = "Production",
                isPrimary = true,
                requiresApproval = false,
            }));
        }
    }

    private static string Sha256Hex(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    [Fact]
    public async Task A_package_file_from_another_site_is_checked_loaded_as_an_imported_project_deployed_and_rolled_back()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "gpmf.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpmf.releaser", "ProcessEngineer");
        var engineer = await factory.LoginAsync("gpmf.engineer", TestUsers.Password);
        var releaser = await factory.LoginAsync("gpmf.releaser", TestUsers.Password);

        await ReleaseProcessAsync(engineer, releaser, "GPMF-SOURCE");
        var project = await Ok(engineer.PostJsonAsync($"{Deployment}/projects", new { code = "GPMF-PRJ", name = "File project" }));
        var projectId = project.GetProperty("id").GetGuid();
        await Ok(engineer.PostJsonAsync($"{Deployment}/projects/{projectId}/items", new { kind = "ProcessDefinition", code = "GPMF-SOURCE" }));
        var package = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId, method = "Everything" }));
        var file = await Ok(engineer.GetAsync($"{Deployment}/packages/{package.GetProperty("id").GetGuid()}/file"));
        var content = file.GetProperty("content").GetString()!;
        file.GetProperty("checksum").GetString().ShouldBe(Sha256Hex(content));

        // A changed file is refused.
        var tamperedContent = content.Replace("GPMF-SOURCE", "GPMF-EVIL");
        (await engineer.PostJsonAsync($"{Deployment}/packages/load", new { content = tamperedContent, checksum = file.GetProperty("checksum").GetString() })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Loading the package again is harmless: it is the same package.
        var again = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/load", new { content, checksum = file.GetProperty("checksum").GetString() }));
        again.GetProperty("id").GetGuid().ShouldBe(package.GetProperty("id").GetGuid());

        // Pretend the file came from the head office with a process this system does not have yet.
        var remoteContent = JsonNode.Parse(content)!.AsObject();
        remoteContent["projectCode"] = "GPMF-HQ";
        remoteContent["projectName"] = "Head office project";
        remoteContent["sourceSite"] = "HQ";
        var remoteItem = remoteContent["items"]![0]!.AsObject();
        var processContent = JsonNode.Parse(remoteItem["contentJson"]!.GetValue<string>())!.AsObject();
        processContent["code"] = "GPMF-NEW";
        processContent["name"] = "Process from head office";
        remoteItem["code"] = "GPMF-NEW";
        remoteItem["name"] = "Process from head office";
        remoteItem["contentJson"] = processContent.ToJsonString();
        var hashedContent = JsonSerializer.Serialize(new
        {
            name = processContent["name"]!.GetValue<string>(),
            description = processContent["description"]?.GetValue<string>(),
            category = processContent["category"]?.GetValue<string>(),
            isTemplate = processContent["isTemplate"]!.GetValue<bool>(),
            graphJson = processContent["graphJson"]!.GetValue<string>(),
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        remoteItem["contentHash"] = Sha256Hex(hashedContent);
        var remoteJson = remoteContent.ToJsonString();
        var loaded = await Ok(engineer.PostJsonAsync($"{Deployment}/packages/load", new { content = remoteJson, checksum = Sha256Hex(remoteJson) }));
        loaded.GetProperty("origin").GetString().ShouldBe("Loaded");
        loaded.GetProperty("sourceSite").GetString().ShouldBe("HQ");

        // The project came along as an imported, read-only project.
        var projects = (await Ok(engineer.GetAsync($"{Deployment}/projects?search=GPMF-HQ"))).EnumerateArray().ToList();
        projects.Count.ShouldBe(1);
        projects[0].GetProperty("isImported").GetBoolean().ShouldBeTrue();
        var importedId = projects[0].GetProperty("id").GetGuid();
        (await engineer.PutJsonAsync($"{Deployment}/projects/{importedId}", new { code = "GPMF-HQ", name = "Changed" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await engineer.PostJsonAsync($"{Deployment}/packages/generate", new { projectId = importedId, method = "Everything" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Sending to a system that is not reachable fails cleanly and is recorded.
        await Ok(admin.PostJsonAsync($"{Deployment}/environments", new
        {
            code = "GPMF-FAR", name = "Far away", kind = "Test", address = "https://far-away.invalid", secretName = "far-token", isPrimary = false, requiresApproval = false,
        }));
        var sent = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/send",
            new { packageId = loaded.GetProperty("id").GetGuid(), environmentCode = "GPMF-FAR", deployAfterSend = true }));
        sent.GetProperty("status").GetString().ShouldBe("Failed");
        sent.GetProperty("errorDescription").GetString()!.ShouldNotBeNullOrWhiteSpace();
        (await engineer.PostJsonAsync(
            $"{Deployment}/actions/deploy",
            new { packageId = loaded.GetProperty("id").GetGuid(), environmentCode = "GPMF-FAR" })).StatusCode
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Deploy here: the process is new, so it is created and released, and the site of origin is remembered.
        var deployed = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/deploy",
            new { packageId = loaded.GetProperty("id").GetGuid(), environmentCode = "LOCAL", withDependencies = true }));
        deployed.GetProperty("status").GetString().ShouldBe("Succeeded");
        deployed.GetProperty("results")[0].GetProperty("outcome").GetString().ShouldBe("Created");
        var created = await Ok(engineer.GetAsync($"{Processes}/definitions/GPMF-NEW"));
        created.GetProperty("activeVersionNumber").GetInt32().ShouldBe(1);
        created.GetProperty("isActive").GetBoolean().ShouldBeTrue();

        // Rolling back switches the created process off (processes are never deleted).
        var rolledBack = await Ok(engineer.PostJsonAsync(
            $"{Deployment}/actions/{deployed.GetProperty("id").GetGuid()}/rollback",
            new { reason = "Not wanted here" }));
        rolledBack.GetProperty("status").GetString().ShouldBe("Succeeded");
        (await Ok(engineer.GetAsync($"{Processes}/definitions/GPMF-NEW"))).GetProperty("isActive").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task The_separate_global_process_manager_app_can_read_the_permissions_of_the_signed_in_user()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "gpm.app.engineer", "ProcessEngineer");
        await TestUsers.CreateAsync(admin, "gpm.app.operator", "Operator");
        var engineer = await factory.LoginAsync("gpm.app.engineer", TestUsers.Password);
        var operatorClient = await factory.LoginAsync("gpm.app.operator", TestUsers.Password);

        var engineerPermissions = (await Ok(engineer.GetAsync("/api/v1/auth/permissions")))
            .EnumerateArray().Select(permission => permission.GetString()).ToList();
        engineerPermissions.ShouldContain("gpm.design");

        var operatorPermissions = (await Ok(operatorClient.GetAsync("/api/v1/auth/permissions")))
            .EnumerateArray().Select(permission => permission.GetString()).ToList();
        operatorPermissions.ShouldNotContain("gpm.design");
        operatorPermissions.ShouldNotContain("gpm.deploy");
    }

    [Fact]
    public async Task The_hub_registers_services_checks_their_health_and_finds_drift()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "gpm.hub.operator", "Operator");
        var operatorClient = await factory.LoginAsync("gpm.hub.operator", TestUsers.Password);

        // The node: an environment that reports its deployed build, and an API service that belongs to it.
        await Ok(admin.PostJsonAsync(
            $"{Deployment}/environments",
            new { code = "HUB-B", name = "Plant B", kind = "Production", address = "http://127.0.0.1:1", secretName = "hub-b" }));
        await Ok(admin.PostJsonAsync(
            $"{Deployment}/notifications",
            new { environmentCode = "HUB-B", projectCode = "HUB-PROJECT", buildNumber = 2, deployedAtUtc = DateTimeOffset.UtcNow, deployedBy = "plant b" }));
        var service = await Ok(admin.PostJsonAsync(
            $"{Deployment}/services",
            new { code = "HUB-B-API", name = "API of plant B", kind = "MesApi", baseAddress = "http://127.0.0.1:1", environmentCode = "HUB-B", secretName = "hub-b", acceptsPackages = true }));
        var serviceId = service.GetProperty("id").GetGuid();
        service.GetProperty("syncStatus").GetString().ShouldBe("Unknown");
        (await admin.PostJsonAsync($"{Deployment}/services", new { code = "HUB-B-API", name = "Again", kind = "MesApi", baseAddress = "http://127.0.0.1:2" }))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await operatorClient.PostJsonAsync($"{Deployment}/services", new { code = "NOPE", name = "No", kind = "Portal", baseAddress = "http://localhost:5100" }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // The service reports an older build than the hub expects: drift.
        await Ok(admin.PostJsonAsync(
            $"{Deployment}/services/heartbeat",
            new { serviceCode = "HUB-B-API", version = "9.9.9", builds = new Dictionary<string, int> { ["HUB-PROJECT"] = 1 } }));
        var drift = await Ok(admin.GetAsync($"{Deployment}/services/{serviceId}/drift"));
        drift.GetProperty("syncStatus").GetString().ShouldBe("Drifted");
        drift.GetProperty("drift")[0].GetProperty("kind").GetString().ShouldBe("Behind");
        drift.GetProperty("drift")[0].GetProperty("expectedBuild").GetInt32().ShouldBe(2);

        // It catches up: back in step.
        await Ok(admin.PostJsonAsync(
            $"{Deployment}/services/heartbeat",
            new { serviceCode = "HUB-B-API", version = "9.9.9", builds = new Dictionary<string, int> { ["HUB-PROJECT"] = 2 } }));
        (await Ok(admin.GetAsync($"{Deployment}/services/{serviceId}/drift"))).GetProperty("syncStatus").GetString().ShouldBe("InSync");

        // Nothing listens on the address: two checks in a row make the service Down and Unreachable.
        await Ok(admin.PostAsync($"{Deployment}/services/check?id={serviceId}", null));
        var afterSecondCheck = await Ok(admin.PostAsync($"{Deployment}/services/check?id={serviceId}", null));
        afterSecondCheck[0].GetProperty("health").GetString().ShouldBe("Down");
        afterSecondCheck[0].GetProperty("syncStatus").GetString().ShouldBe("Unreachable");

        var overview = await Ok(admin.GetAsync($"{Deployment}/services"));
        overview.GetProperty("downCount").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        var events = await Ok(admin.GetAsync($"{Deployment}/services/{serviceId}/events"));
        events.EnumerateArray().Select(entry => entry.GetProperty("kind").GetString()).ShouldContain("Health");

        // Pushing a package that does not exist is refused; an operator may not push at all.
        (await admin.PostJsonAsync($"{Deployment}/services/push", new { packageId = Guid.NewGuid(), deployAfterSend = false }))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await operatorClient.PostJsonAsync($"{Deployment}/services/push", new { packageId = Guid.NewGuid(), deployAfterSend = false }))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // The node information other hubs read.
        var nodeInfo = await Ok(admin.GetAsync($"{Deployment}/node-info"));
        nodeInfo.GetProperty("siteCode").GetString().ShouldNotBeNullOrWhiteSpace();
    }
}
