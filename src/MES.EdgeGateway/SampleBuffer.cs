using System.Globalization;
using MES.Domain.Machines;
using MES.MachineIntegration.Edge;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace MES.EdgeGateway;

/// <summary>A batch taken from the buffer for upload. It keeps its id until the MES confirms it (idempotent retries).</summary>
public sealed record BufferedBatch(Guid BatchId, long LastSampleId, IReadOnlyList<EdgeSample> Samples);

/// <summary>
/// Store-and-forward buffer on the gateway disk (SQLite). Samples stay here until the MES confirms them, so nothing is
/// lost while the network or the MES is down or the gateway restarts. When the buffer is full the oldest samples are
/// dropped and counted, and the count is reported to the MES.
/// </summary>
public sealed class SampleBuffer : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly long _maximumSamples;
    private readonly Lock _lock = new();

    public SampleBuffer(IOptions<EdgeGatewayOptions> options)
        : this(Path.Combine(options.Value.DataDirectory, "buffer.db"), options.Value.MaximumBufferedSamples)
    {
    }

    public SampleBuffer(string databasePath, long maximumSamples)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        _maximumSamples = maximumSamples;
        _connection = new SqliteConnection($"Data Source={databasePath}");
        _connection.Open();
        Execute("PRAGMA journal_mode=WAL;");
        Execute("""
            CREATE TABLE IF NOT EXISTS Samples (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TagId TEXT NOT NULL,
                Value TEXT NOT NULL,
                Quality INTEGER NOT NULL,
                TimestampUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS PendingBatch (
                Singleton INTEGER PRIMARY KEY CHECK (Singleton = 1),
                BatchId TEXT NOT NULL,
                LastSampleId INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Counters (
                Name TEXT PRIMARY KEY,
                Value INTEGER NOT NULL);
            """);
    }

    public long DroppedSampleCount
    {
        get
        {
            lock (_lock)
            {
                using var command = _connection.CreateCommand();
                command.CommandText = "SELECT Value FROM Counters WHERE Name = 'Dropped';";
                var result = command.ExecuteScalar();
                if (result is null)
                {
                    return 0;
                }
                return Convert.ToInt64(result, CultureInfo.InvariantCulture);
            }
        }
    }

    public void Add(IReadOnlyList<EdgeSample> samples)
    {
        if (samples.Count == 0)
        {
            return;
        }
        lock (_lock)
        {
            using var transaction = _connection.BeginTransaction();
            using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText =
                "INSERT INTO Samples (TagId, Value, Quality, TimestampUtc) VALUES ($tagId, $value, $quality, $timestamp);";
            var tagIdParameter = command.Parameters.Add("$tagId", SqliteType.Text);
            var valueParameter = command.Parameters.Add("$value", SqliteType.Text);
            var qualityParameter = command.Parameters.Add("$quality", SqliteType.Integer);
            var timestampParameter = command.Parameters.Add("$timestamp", SqliteType.Text);
            foreach (var sample in samples)
            {
                tagIdParameter.Value = sample.TagId.ToString();
                valueParameter.Value = sample.Value;
                qualityParameter.Value = (int)sample.Quality;
                timestampParameter.Value = sample.TimestampUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
                command.ExecuteNonQuery();
            }
            transaction.Commit();
            DropOldestOverLimit();
        }
    }

    public long Count()
    {
        lock (_lock)
        {
            return CountSamples();
        }
    }

    public DateTimeOffset? OldestTimestamp()
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = "SELECT TimestampUtc FROM Samples ORDER BY Id LIMIT 1;";
            var result = command.ExecuteScalar();
            if (result is not string text)
            {
                return null;
            }
            return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        }
    }

    /// <summary>
    /// The next batch to upload. A batch that was sent but not confirmed is sent again with the same id and the
    /// same samples, so the MES can recognise the retry.
    /// </summary>
    public BufferedBatch? TakeBatch(int maximumSamples)
    {
        lock (_lock)
        {
            var pending = ReadPendingBatch();
            if (pending is not null)
            {
                var pendingSamples = ReadSamples(pending.Value.LastSampleId, maximumSamples: null);
                return new BufferedBatch(pending.Value.BatchId, pending.Value.LastSampleId, pendingSamples.Samples);
            }

            var next = ReadSamples(lastSampleId: null, maximumSamples);
            if (next.Samples.Count == 0)
            {
                return null;
            }
            var batchId = Guid.CreateVersion7();
            using var command = _connection.CreateCommand();
            command.CommandText =
                "INSERT INTO PendingBatch (Singleton, BatchId, LastSampleId) VALUES (1, $batchId, $lastSampleId);";
            command.Parameters.AddWithValue("$batchId", batchId.ToString());
            command.Parameters.AddWithValue("$lastSampleId", next.LastSampleId);
            command.ExecuteNonQuery();
            return new BufferedBatch(batchId, next.LastSampleId, next.Samples);
        }
    }

    /// <summary>Removes the samples of a batch the MES has confirmed.</summary>
    public void Confirm(BufferedBatch batch)
    {
        lock (_lock)
        {
            using var transaction = _connection.BeginTransaction();
            using var deleteSamples = _connection.CreateCommand();
            deleteSamples.Transaction = transaction;
            deleteSamples.CommandText = "DELETE FROM Samples WHERE Id <= $lastSampleId;";
            deleteSamples.Parameters.AddWithValue("$lastSampleId", batch.LastSampleId);
            deleteSamples.ExecuteNonQuery();

            using var deletePending = _connection.CreateCommand();
            deletePending.Transaction = transaction;
            deletePending.CommandText = "DELETE FROM PendingBatch;";
            deletePending.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private (long LastSampleId, IReadOnlyList<EdgeSample> Samples) ReadSamples(long? lastSampleId, int? maximumSamples)
    {
        using var command = _connection.CreateCommand();
        if (lastSampleId is not null)
        {
            command.CommandText = "SELECT Id, TagId, Value, Quality, TimestampUtc FROM Samples WHERE Id <= $lastSampleId ORDER BY Id;";
            command.Parameters.AddWithValue("$lastSampleId", lastSampleId.Value);
        }
        else
        {
            command.CommandText = "SELECT Id, TagId, Value, Quality, TimestampUtc FROM Samples ORDER BY Id LIMIT $limit;";
            command.Parameters.AddWithValue("$limit", maximumSamples ?? int.MaxValue);
        }

        var samples = new List<EdgeSample>();
        long highestId = lastSampleId ?? 0;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt64(0);
            var tagId = Guid.Parse(reader.GetString(1));
            var value = reader.GetString(2);
            var quality = (TagQuality)reader.GetInt32(3);
            var timestamp = DateTimeOffset.Parse(
                reader.GetString(4),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal);
            samples.Add(new EdgeSample(tagId, value, quality, timestamp));
            if (id > highestId)
            {
                highestId = id;
            }
        }
        return (highestId, samples);
    }

    private (Guid BatchId, long LastSampleId)? ReadPendingBatch()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT BatchId, LastSampleId FROM PendingBatch WHERE Singleton = 1;";
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }
        return (Guid.Parse(reader.GetString(0)), reader.GetInt64(1));
    }

    private long CountSamples()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Samples;";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private void DropOldestOverLimit()
    {
        var count = CountSamples();
        var excess = count - _maximumSamples;
        if (excess <= 0)
        {
            return;
        }

        // Samples that belong to a batch already sent are never dropped, so a retry still matches its first attempt.
        var pending = ReadPendingBatch();
        long protectedUpToId = 0;
        if (pending is not null)
        {
            protectedUpToId = pending.Value.LastSampleId;
        }

        using var transaction = _connection.BeginTransaction();
        using var deleteCommand = _connection.CreateCommand();
        deleteCommand.Transaction = transaction;
        deleteCommand.CommandText = """
            DELETE FROM Samples WHERE Id IN (
                SELECT Id FROM Samples WHERE Id > $protectedUpToId ORDER BY Id LIMIT $excess);
            """;
        deleteCommand.Parameters.AddWithValue("$protectedUpToId", protectedUpToId);
        deleteCommand.Parameters.AddWithValue("$excess", excess);
        var dropped = deleteCommand.ExecuteNonQuery();

        using var counterCommand = _connection.CreateCommand();
        counterCommand.Transaction = transaction;
        counterCommand.CommandText = """
            INSERT INTO Counters (Name, Value) VALUES ('Dropped', $dropped)
            ON CONFLICT(Name) DO UPDATE SET Value = Value + $dropped;
            """;
        counterCommand.Parameters.AddWithValue("$dropped", dropped);
        counterCommand.ExecuteNonQuery();
        transaction.Commit();
    }

    private void Execute(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
