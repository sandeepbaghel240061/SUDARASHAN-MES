using MES.Domain.Machines;
using MES.MachineIntegration.Services;

namespace MES.Web.Components.Pages.Machines;

/// <summary>Editable fields of a machine connection (shared by the create and edit dialogs).</summary>
public sealed class ConnectionFormModel
{
    public Guid? MachineId { get; set; }
    public Guid? EdgeGatewayId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public MachineProtocol Protocol { get; set; } = MachineProtocol.ModbusTcp;
    public string Endpoint { get; set; } = "";
    public int? Port { get; set; }
    public string? OptionsJson { get; set; }
    public int PollingIntervalMilliseconds { get; set; } = 1000;
    public int TimeoutMilliseconds { get; set; } = 3000;
    public int ReconnectMinimumSeconds { get; set; } = 2;
    public int ReconnectMaximumSeconds { get; set; } = 60;
    public bool AutoReportProduction { get; set; }

    public static ConnectionFormModel From(ConnectionDto connection)
    {
        var summary = connection.Summary;
        var model = new ConnectionFormModel();
        model.MachineId = summary.MachineId;
        model.EdgeGatewayId = summary.EdgeGatewayId;
        model.Code = summary.Code;
        model.Name = summary.Name;
        model.Protocol = summary.Protocol;
        model.Endpoint = summary.Endpoint;
        model.Port = summary.Port;
        model.OptionsJson = connection.OptionsJson;
        model.PollingIntervalMilliseconds = connection.PollingIntervalMilliseconds;
        model.TimeoutMilliseconds = connection.TimeoutMilliseconds;
        model.ReconnectMinimumSeconds = connection.ReconnectMinimumSeconds;
        model.ReconnectMaximumSeconds = connection.ReconnectMaximumSeconds;
        model.AutoReportProduction = summary.AutoReportProduction;
        return model;
    }

    public ConnectionRequest ToRequest(Guid? version)
    {
        return new ConnectionRequest(
            MachineId ?? Guid.Empty,
            EdgeGatewayId ?? Guid.Empty,
            Code,
            Name,
            Protocol,
            Endpoint,
            Port,
            OptionsJson,
            PollingIntervalMilliseconds,
            TimeoutMilliseconds,
            ReconnectMinimumSeconds,
            ReconnectMaximumSeconds,
            AutoReportProduction,
            version);
    }
}
