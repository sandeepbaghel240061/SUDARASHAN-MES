using MES.Domain.Machines;
using MES.EdgeGateway;
using MES.MachineIntegration.Drivers;
using MES.MachineIntegration.Edge;
using Microsoft.Extensions.Logging.Abstractions;

namespace MES.UnitTests.Machines;

public sealed class EdgeGatewayTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mes-edge-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Buffer_keeps_samples_until_the_batch_is_confirmed_and_retries_with_the_same_batch()
    {
        using var buffer = new SampleBuffer(Path.Combine(_directory, "buffer.db"), maximumSamples: 1000);
        buffer.Add(Samples(5));

        var firstAttempt = buffer.TakeBatch(3)!;
        firstAttempt.Samples.Count.ShouldBe(3);

        // The upload failed: the next attempt sends the same batch again, even if new samples arrived meanwhile.
        buffer.Add(Samples(2));
        var retry = buffer.TakeBatch(3)!;
        retry.BatchId.ShouldBe(firstAttempt.BatchId);
        retry.Samples.Count.ShouldBe(3);

        buffer.Confirm(retry);
        buffer.Count().ShouldBe(4);
        var nextBatch = buffer.TakeBatch(10)!;
        nextBatch.BatchId.ShouldNotBe(firstAttempt.BatchId);
        nextBatch.Samples.Count.ShouldBe(4);
    }

    [Fact]
    public void Buffer_survives_a_restart()
    {
        var path = Path.Combine(_directory, "buffer.db");
        Guid pendingBatchId;
        using (var buffer = new SampleBuffer(path, maximumSamples: 1000))
        {
            buffer.Add(Samples(4));
            pendingBatchId = buffer.TakeBatch(2)!.BatchId;
        }

        using var reopened = new SampleBuffer(path, maximumSamples: 1000);
        reopened.Count().ShouldBe(4);
        reopened.TakeBatch(2)!.BatchId.ShouldBe(pendingBatchId);
    }

    [Fact]
    public void Full_buffer_drops_the_oldest_samples_and_counts_them()
    {
        using var buffer = new SampleBuffer(Path.Combine(_directory, "buffer.db"), maximumSamples: 10);
        buffer.Add(Samples(15));

        buffer.Count().ShouldBe(10);
        buffer.DroppedSampleCount.ShouldBe(5);
    }

    [Fact]
    public void Runner_forwards_only_changes_scales_values_and_flags_urgent_tags()
    {
        var counterTag = new EdgeTagDefinition(Guid.NewGuid(), "COUNT", "holding:0", TagDataType.Int32, TagAccess.Read, 1m, 0m, 0m, false);
        var temperatureTag = new EdgeTagDefinition(Guid.NewGuid(), "TEMP", "holding:2", TagDataType.Int16, TagAccess.Read, 0.1m, 0m, 0.5m, false);
        var triggerTag = new EdgeTagDefinition(Guid.NewGuid(), "TRIGGER", "coil:0", TagDataType.Boolean, TagAccess.Read, 1m, 0m, 0m, true);
        var sink = new RecordingSink();
        var runner = CreateRunner([counterTag, temperatureTag, triggerTag], sink);
        var now = DateTimeOffset.UtcNow;

        runner.ForwardChangedValues(
        [
            new DriverReading(counterTag.TagId, "10", TagQuality.Good, now),
            new DriverReading(temperatureTag.TagId, "655", TagQuality.Good, now),
            new DriverReading(triggerTag.TagId, "false", TagQuality.Good, now),
        ]);
        sink.Samples.Count.ShouldBe(3);
        sink.Samples.Single(sample => sample.TagId == temperatureTag.TagId).Value.ShouldBe("65.5");

        sink.Clear();
        runner.ForwardChangedValues(
        [
            new DriverReading(counterTag.TagId, "10", TagQuality.Good, now),
            new DriverReading(temperatureTag.TagId, "657", TagQuality.Good, now),
            new DriverReading(triggerTag.TagId, "true", TagQuality.Good, now),
        ]);
        // The counter did not change and 65.7 is within the 0.5 deadband; only the trigger changed.
        sink.Samples.Count.ShouldBe(1);
        sink.Samples[0].TagId.ShouldBe(triggerTag.TagId);
        sink.ImmediateUploadRequests.ShouldBe(1);

        sink.Clear();
        runner.ForwardChangedValues([DriverReading.Bad(counterTag.TagId, now, "timeout")]);
        runner.ForwardChangedValues([DriverReading.Bad(counterTag.TagId, now, "timeout")]);
        sink.Samples.Count.ShouldBe(1);
        sink.Samples[0].Quality.ShouldBe(TagQuality.Bad);
    }

    [Fact]
    public void Command_ledger_executes_each_command_once()
    {
        var ledger = new GatewayCommandLedger();
        var commandId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        ledger.TryBegin(commandId, now).ShouldBeTrue();
        ledger.TryBegin(commandId, now).ShouldBeFalse();
    }

    [Fact]
    public async Task Simulator_counts_parts_and_remembers_written_values()
    {
        var epoch = new DateTimeOffset(2026, 12, 17, 0, 0, 0, TimeSpan.Zero);
        var goodTag = new EdgeTagDefinition(Guid.NewGuid(), "GOOD", "good-count", TagDataType.Int32, TagAccess.Read, 1m, 0m, 0m, false);
        var scrapTag = new EdgeTagDefinition(Guid.NewGuid(), "SCRAP", "scrap-count", TagDataType.Int32, TagAccess.Read, 1m, 0m, 0m, false);
        var runningTag = new EdgeTagDefinition(Guid.NewGuid(), "RUN", "running", TagDataType.Boolean, TagAccess.Read, 1m, 0m, 0m, false);
        var memoryTag = new EdgeTagDefinition(Guid.NewGuid(), "ACK", "memory", TagDataType.Int16, TagAccess.ReadWrite, 1m, 0m, 0m, false);
        var connection = new EdgeConnectionDefinition(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "SIM",
            "M1",
            MachineProtocol.Simulator,
            "simulator",
            null,
            "{\"cycleMilliseconds\": 1000, \"scrapEvery\": 10, \"faultEvery\": 0}",
            1000,
            1000,
            1,
            5,
            [goodTag, scrapTag, runningTag, memoryTag]);
        var simulator = new SimulatorDriver(connection, epoch);

        simulator.ValueAt(goodTag, epoch.AddSeconds(100)).ShouldBe("90");
        simulator.ValueAt(scrapTag, epoch.AddSeconds(100)).ShouldBe("10");
        simulator.ValueAt(runningTag, epoch.AddSeconds(100)).ShouldBe("true");

        await simulator.WriteAsync(memoryTag, "2", TestContext.Current.CancellationToken);
        simulator.ValueAt(memoryTag, epoch).ShouldBe("2");
    }

    [Fact]
    public void Driver_factory_refuses_the_simulator_unless_simulation_is_allowed()
    {
        var factory = new DriverFactory(NullLoggerFactory.Instance);
        var connection = new EdgeConnectionDefinition(
            Guid.NewGuid(), Guid.NewGuid(), "SIM", "M1", MachineProtocol.Simulator, "simulator", null, null, 1000, 1000, 1, 5, []);

        Should.Throw<InvalidOperationException>(() => factory.Create(connection, allowSimulation: false));
        factory.Create(connection, allowSimulation: true).ShouldBeOfType<SimulatorDriver>();
    }

    private static ConnectionRunner CreateRunner(IReadOnlyList<EdgeTagDefinition> tags, ISampleSink sink)
    {
        var connection = new EdgeConnectionDefinition(
            Guid.NewGuid(), Guid.NewGuid(), "PLC", "M1", MachineProtocol.ModbusTcp, "127.0.0.1", 502, null, 1000, 1000, 1, 5, tags);
        return new ConnectionRunner(
            connection,
            new DriverFactory(NullLoggerFactory.Instance),
            allowSimulation: false,
            sink,
            new GatewayCommandLedger(),
            TimeProvider.System,
            TimeSpan.FromMinutes(5),
            NullLogger.Instance);
    }

    private static List<EdgeSample> Samples(int count)
    {
        var samples = new List<EdgeSample>();
        for (var index = 0; index < count; index++)
        {
            samples.Add(new EdgeSample(Guid.NewGuid(), index.ToString(), TagQuality.Good, DateTimeOffset.UtcNow));
        }
        return samples;
    }

    private sealed class RecordingSink : ISampleSink
    {
        public List<EdgeSample> Samples { get; } = [];
        public int ImmediateUploadRequests { get; private set; }

        public void Add(IReadOnlyList<EdgeSample> samples)
        {
            Samples.AddRange(samples);
        }

        public void RequestImmediateUpload()
        {
            ImmediateUploadRequests = ImmediateUploadRequests + 1;
        }

        public void Clear()
        {
            Samples.Clear();
            ImmediateUploadRequests = 0;
        }
    }
}
