using MES.OpcSimulator;

namespace MES.OpcSimulator;

// Simulated OPC UA server for the Machine Integrator: a press with counters, temperatures, states, setpoints and
// writable command tags. Run it next to the edge gateway; never point production machines at it.
//
//   dotnet run --project src/MES.OpcSimulator -- --url opc.tcp://0.0.0.0:4840/SudarashanSimulator
//   dotnet run --project src/MES.OpcSimulator -- provision --api http://localhost:8081 --user admin --confirm-simulation
//   Options: --url <endpoint>  --tick <milliseconds>  --idle (start stopped)  --list (print the tags and exit)

public static class SimulatorEntryPoint
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "provision")
        {
            return await ProvisionCommand.RunAsync(args[1..]);
        }

        var options = new SimulatedOpcServerOptions();
        var listTagsOnly = false;
        for (var argumentIndex = 0; argumentIndex < args.Length; argumentIndex++)
        {
            switch (args[argumentIndex])
            {
                case "--url" when argumentIndex + 1 < args.Length:
                    options.EndpointUrl = args[++argumentIndex];
                    break;
                case "--tick" when argumentIndex + 1 < args.Length:
                    options.TickMilliseconds = int.Parse(args[++argumentIndex]);
                    break;
                case "--pki" when argumentIndex + 1 < args.Length:
                    options.PkiPath = args[++argumentIndex];
                    break;
                case "--idle":
                    options.StartRunning = false;
                    break;
                case "--list":
                    listTagsOnly = true;
                    break;
            }
        }

        if (listTagsOnly)
        {
            foreach (var tag in SimulatedTagCatalog.All)
            {
                var access = tag.IsWritable ? "read/write" : "read";
                Console.WriteLine($"{SimulatedTagCatalog.NodeIdText(tag),-58} {tag.DataType,-8} {access,-10} {tag.Description}");
            }
            return 0;
        }

        await using var host = new SimulatedOpcServerHost(options);
        await host.StartAsync();
        Console.WriteLine($"SUDARASHAN-MES OPC UA simulator is running at {options.EndpointUrl}");
        Console.WriteLine($"Tags: {SimulatedTagCatalog.All.Count}. Node ids look like ns=2;s=Line1.Press1.Counters.GoodCount. Press Ctrl+C to stop.");

        using var stopSignal = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArguments) =>
        {
            eventArguments.Cancel = true;
            stopSignal.Cancel();
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => stopSignal.Cancel();
        try
        {
            await Task.Delay(Timeout.Infinite, stopSignal.Token);
        }
        catch (OperationCanceledException)
        {
            // Stopping.
        }
        await host.StopAsync();
        return 0;

    }
}
