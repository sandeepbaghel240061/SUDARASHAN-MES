using System.Net.Http.Json;
using System.Text.Json;

namespace MES.OpcSimulator.Provisioning;

/// <summary>
/// Sets up the Machine Integrator demo against a running MES through its REST API: a simulated machine, an edge
/// gateway, an OPC UA connection to the simulator with all its tags (grouped into point groups), a business process,
/// and action groups that use every trigger type and every action type of the Machine Integrator. Running it twice is
/// safe: what exists is kept, what is missing is added.
/// </summary>
public sealed class OpcDemoProvisioner(MesApiClient api, OpcDemoSettings settings)
{
    private const string Machines = "/api/v1/machines";
    private const string Integrator = "/api/v1/integrator";

    private readonly OpcDemoResult _result = new();

    /// <summary>
    /// Creates or completes the demo. When <paramref name="releaseApi"/> is given (a second person with the process
    /// engineer role) the demo process is released with it; the four-eyes rule forbids the designer from releasing.
    /// </summary>
    public async Task<OpcDemoResult> ProvisionAsync(
        bool issueGatewayKey,
        MesApiClient? releaseApi,
        CancellationToken cancellationToken)
    {
        await FindOrCreateMachineAsync(cancellationToken);
        await FindOrCreateGatewayAsync(issueGatewayKey, cancellationToken);
        await FindOrCreateConnectionAsync(cancellationToken);
        await AddMissingTagsAsync(cancellationToken);
        await CreateProcessAsync(releaseApi, cancellationToken);
        await CreateActionGroupsAsync(cancellationToken);
        await api.PostAsync($"{Integrator}/gateways/{_result.GatewayId}/refresh", null, cancellationToken);
        return _result;
    }

    // ---- machine, gateway, connection, tags ------------------------------------------------------

    private async Task FindOrCreateMachineAsync(CancellationToken cancellationToken)
    {
        var machineOptions = (await api.GetAsync($"{Machines}/options", cancellationToken)).EnumerateArray().ToList();
        var existingMachine = machineOptions.FirstOrDefault(
            option => option.GetProperty("code").GetString() == OpcDemoSettings.MachineCode);
        if (existingMachine.ValueKind == JsonValueKind.Object)
        {
            _result.MachineId = existingMachine.GetProperty("id").GetGuid();
            _result.PlantId = existingMachine.GetProperty("plantId").GetGuid();
            _result.Messages.Add($"Machine {OpcDemoSettings.MachineCode} exists.");
            return;
        }

        Guid workCenterId;
        Guid plantId;
        if (!string.IsNullOrWhiteSpace(settings.WorkCenterCode))
        {
            var match = machineOptions.FirstOrDefault(
                option => option.GetProperty("workCenterCode").GetString() == settings.WorkCenterCode);
            if (match.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException(
                    $"No machine in work center '{settings.WorkCenterCode}' to take the plant from. Create the work center and one machine first.");
            }
            workCenterId = match.GetProperty("workCenterId").GetGuid();
            plantId = match.GetProperty("plantId").GetGuid();
        }
        else if (machineOptions.Count > 0)
        {
            workCenterId = machineOptions[0].GetProperty("workCenterId").GetGuid();
            plantId = machineOptions[0].GetProperty("plantId").GetGuid();
        }
        else
        {
            throw new InvalidOperationException(
                "The MES has no machine yet, so the simulated machine has no place. Start the API with Seed:DemoData=true or create a work center with a machine.");
        }

        var created = await api.PostAsync(
            "/api/v1/organization/machines",
            new
            {
                parentId = workCenterId,
                code = OpcDemoSettings.MachineCode,
                name = "Simulated press 1 (OPC UA simulator)",
                description = "Machine behind the OPC UA simulator. For development and demonstrations only.",
            },
            cancellationToken);
        _result.MachineId = created.GetProperty("id").GetGuid();
        _result.PlantId = plantId;
        _result.Messages.Add($"Machine {OpcDemoSettings.MachineCode} created.");
    }

    private async Task FindOrCreateGatewayAsync(bool issueGatewayKey, CancellationToken cancellationToken)
    {
        var gateways = (await api.GetAsync($"{Machines}/gateways?plantId={_result.PlantId}", cancellationToken))
            .EnumerateArray()
            .ToList();
        var existingGateway = gateways.FirstOrDefault(
            gateway => gateway.GetProperty("code").GetString() == OpcDemoSettings.GatewayCode);
        var isNewGateway = existingGateway.ValueKind != JsonValueKind.Object;
        if (isNewGateway)
        {
            var created = await api.PostAsync(
                $"{Machines}/gateways",
                new
                {
                    plantId = _result.PlantId,
                    code = OpcDemoSettings.GatewayCode,
                    name = "OPC UA simulation gateway",
                    description = "Runs next to the OPC UA simulator.",
                },
                cancellationToken);
            _result.GatewayId = created.GetProperty("id").GetGuid();
            _result.Messages.Add($"Gateway {OpcDemoSettings.GatewayCode} created.");
        }
        else
        {
            _result.GatewayId = existingGateway.GetProperty("id").GetGuid();
            _result.Messages.Add($"Gateway {OpcDemoSettings.GatewayCode} exists.");
        }

        if (isNewGateway || issueGatewayKey)
        {
            var keyResponse = await api.PostAsync($"{Machines}/gateways/{_result.GatewayId}/key", null, cancellationToken);
            _result.GatewayKey = keyResponse.GetProperty("key").GetString();
            _result.Messages.Add("A new gateway key was issued (the old key, if any, no longer works).");
        }
    }

    private async Task FindOrCreateConnectionAsync(CancellationToken cancellationToken)
    {
        var connections = (await api.GetAsync($"{Machines}/connections", cancellationToken)).EnumerateArray().ToList();
        var existingConnection = connections.FirstOrDefault(
            connection => connection.GetProperty("code").GetString() == OpcDemoSettings.ConnectionCode);
        if (existingConnection.ValueKind == JsonValueKind.Object)
        {
            _result.ConnectionId = existingConnection.GetProperty("id").GetGuid();
            _result.Messages.Add($"Connection {OpcDemoSettings.ConnectionCode} exists.");
            return;
        }

        // The simulator offers only the unsecured endpoint, so security is switched off for this connection.
        var optionsJson = JsonSerializer.Serialize(
            new { useSecurity = false, autoAcceptUntrustedCertificates = true },
            MesApiClient.JsonOptions);
        var created = await api.PostAsync(
            $"{Machines}/connections",
            new
            {
                machineId = _result.MachineId,
                edgeGatewayId = _result.GatewayId,
                code = OpcDemoSettings.ConnectionCode,
                name = "OPC UA simulator",
                protocol = "OpcUa",
                endpoint = settings.OpcEndpoint,
                optionsJson,
                pollingIntervalMilliseconds = settings.PollingIntervalMilliseconds,
                timeoutMilliseconds = 5000,
            },
            cancellationToken);
        _result.ConnectionId = created.GetProperty("summary").GetProperty("id").GetGuid();
        _result.Messages.Add($"Connection {OpcDemoSettings.ConnectionCode} created for {settings.OpcEndpoint}.");
    }

    private async Task AddMissingTagsAsync(CancellationToken cancellationToken)
    {
        var connection = await api.GetAsync($"{Machines}/connections/{_result.ConnectionId}", cancellationToken);
        foreach (var existingTag in connection.GetProperty("tags").EnumerateArray())
        {
            _result.TagIdsByCode[existingTag.GetProperty("code").GetString()!] = existingTag.GetProperty("id").GetGuid();
        }

        var addedCount = 0;
        foreach (var tag in SimulatedTagCatalog.All)
        {
            if (_result.TagIdsByCode.ContainsKey(tag.Name))
            {
                continue;
            }
            var updatedConnection = await api.PostAsync(
                $"{Machines}/connections/{_result.ConnectionId}/tags",
                new
                {
                    code = tag.Name,
                    name = tag.Name,
                    address = SimulatedTagCatalog.NodeIdText(tag),
                    dataType = ToMesDataType(tag.DataType),
                    access = tag.IsWritable ? "ReadWrite" : "Read",
                    role = ToSignalRole(tag),
                    pointGroup = tag.Group,
                },
                cancellationToken);
            foreach (var createdTag in updatedConnection.GetProperty("tags").EnumerateArray())
            {
                _result.TagIdsByCode[createdTag.GetProperty("code").GetString()!] = createdTag.GetProperty("id").GetGuid();
            }
            addedCount++;
        }
        _result.Messages.Add($"{addedCount} tags added, {SimulatedTagCatalog.All.Count - addedCount} existed.");
    }

    private static string ToMesDataType(SimulatedDataType dataType)
    {
        switch (dataType)
        {
            case SimulatedDataType.Boolean:
                return "Boolean";
            case SimulatedDataType.Int32:
                return "Int32";
            case SimulatedDataType.UInt32:
                return "UInt32";
            case SimulatedDataType.Double:
                return "Float64";
            default:
                return "String";
        }
    }

    private static string ToSignalRole(SimulatedTag tag)
    {
        switch (tag.FullName)
        {
            case "Status.Running":
                return "Running";
            case "Status.Alarm":
                return "Fault";
            case "Counters.GoodCount":
                return "GoodCount";
            case "Counters.RejectCount":
                return "ScrapCount";
            default:
                return "None";
        }
    }

    // ---- business process started by an action --------------------------------------------------

    private async Task CreateProcessAsync(MesApiClient? releaseApi, CancellationToken cancellationToken)
    {
        var processes = "/api/v1/processes/definitions";
        var existing = await api.HttpClient.GetAsync($"{processes}/{OpcDemoSettings.ProcessCode}", cancellationToken);
        if (existing.IsSuccessStatusCode)
        {
            var existingDefinition = await existing.Content.ReadFromJsonAsync<JsonElement>(MesApiClient.JsonOptions, cancellationToken);
            var isActive = existingDefinition.GetProperty("activeVersionNumber").ValueKind == JsonValueKind.Number;
            if (!isActive && releaseApi is not null)
            {
                await ReleaseProcessAsync(releaseApi, cancellationToken);
                return;
            }
            _result.ProcessReleased = isActive;
            _result.Messages.Add(isActive
                ? $"Process {OpcDemoSettings.ProcessCode} exists."
                : $"Process {OpcDemoSettings.ProcessCode} exists as a draft. Release it with a second person in the Process Builder.");
            return;
        }

        var graphJson = JsonSerializer.Serialize(
            new
            {
                nodes = new object[]
                {
                    new { id = "start", type = "start", name = "Start", x = 60, y = 60 },
                    new
                    {
                        id = "mark",
                        type = "set-variables",
                        name = "Remember milestone",
                        x = 260,
                        y = 60,
                        settings = new { assignments = "milestone = goodCount" },
                    },
                    new { id = "end", type = "end", name = "End", x = 460, y = 60 },
                },
                edges = new object[]
                {
                    new { id = "e1", from = "start", to = "mark", order = 1 },
                    new { id = "e2", from = "mark", to = "end", order = 1 },
                },
                variables = new object[]
                {
                    new { name = "goodCount", type = "Number", direction = "Input", isRequired = true },
                    new { name = "milestone", type = "Number", direction = "Output" },
                },
            },
            MesApiClient.JsonOptions);
        var created = await api.PostAsync(
            processes,
            new { code = OpcDemoSettings.ProcessCode, name = "Simulated press: part count milestone" },
            cancellationToken);
        await api.PutAsync(
            $"{processes}/{OpcDemoSettings.ProcessCode}/graph",
            new { graphJson, definitionVersion = created.GetProperty("version").GetGuid() },
            cancellationToken);

        if (releaseApi is null)
        {
            _result.Messages.Add(
                $"Process {OpcDemoSettings.ProcessCode} is saved as a draft. Release it with a second person in the Process Builder; until then the Invoke process action fails and retries.");
            return;
        }
        await ReleaseProcessAsync(releaseApi, cancellationToken);
    }

    private async Task ReleaseProcessAsync(MesApiClient releaseApi, CancellationToken cancellationToken)
    {
        await releaseApi.PostAsync(
            $"/api/v1/processes/definitions/{OpcDemoSettings.ProcessCode}/versions/1/release",
            new { releaseNote = "Demo process for the OPC UA simulation" },
            cancellationToken);
        _result.ProcessReleased = true;
        _result.Messages.Add($"Process {OpcDemoSettings.ProcessCode} released.");
    }

    // ---- action groups --------------------------------------------------------------------------

    private async Task CreateActionGroupsAsync(CancellationToken cancellationToken)
    {
        var existingGroups = (await api.GetAsync($"{Integrator}/action-groups?gatewayId={_result.GatewayId}", cancellationToken))
            .EnumerateArray()
            .ToList();
        foreach (var existingGroup in existingGroups)
        {
            _result.ActionGroupIdsByCode[existingGroup.GetProperty("code").GetString()!] = existingGroup.GetProperty("id").GetGuid();
        }

        var createdCount = 0;
        foreach (var definition in OpcDemoActionGroups.Build(_result.MachineId))
        {
            if (_result.ActionGroupIdsByCode.ContainsKey(definition.Code))
            {
                continue;
            }
            var pointRequests = definition.PointTagCodes
                .Select(tagCode => new
                {
                    tagId = _result.TagIdsByCode[tagCode],
                    isTrigger = definition.TriggerTagCodes.Contains(tagCode),
                })
                .ToList();
            var createdGroup = await api.PostAsync(
                $"{Integrator}/action-groups",
                new
                {
                    edgeGatewayId = _result.GatewayId,
                    code = definition.Code,
                    name = definition.Name,
                    comment = definition.Comment,
                    isEnabled = true,
                    executeOnStartup = definition.ExecuteOnStartup,
                    executeOnShutdown = definition.ExecuteOnShutdown,
                    executeOnRefresh = definition.ExecuteOnRefresh,
                    intervalSeconds = definition.IntervalSeconds,
                    intervalCondition = definition.IntervalCondition,
                    executeOnPointChange = definition.ExecuteOnPointChange,
                    changeCondition = definition.ChangeCondition,
                    points = pointRequests,
                },
                cancellationToken);
            var groupId = createdGroup.GetProperty("summary").GetProperty("id").GetGuid();
            _result.ActionGroupIdsByCode[definition.Code] = groupId;

            foreach (var action in definition.Actions)
            {
                await api.PostAsync(
                    $"{Integrator}/action-groups/{groupId}/actions",
                    new
                    {
                        code = action.Code,
                        name = action.Name,
                        sequence = action.Sequence,
                        type = action.Type,
                        synchronizationQueue = action.SynchronizationQueue,
                        isPersistent = action.IsPersistent,
                        maximumAttempts = action.MaximumAttempts,
                        retryDelaySeconds = action.RetryDelaySeconds,
                        isEnabled = true,
                        parametersJson = JsonSerializer.Serialize(action.Parameters, MesApiClient.JsonOptions),
                    },
                    cancellationToken);
            }
            createdCount++;
        }
        _result.Messages.Add($"{createdCount} action groups created, {existingGroups.Count} existed.");
    }
}
