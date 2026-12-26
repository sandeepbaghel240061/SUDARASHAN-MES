using System.Globalization;
using MES.Domain.Machines;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace MES.EdgeGateway.Integrator;

/// <summary>
/// The local database of the Machine Integrator client (SQLite, <c>integrator.db</c> in the data folder). It holds the
/// queue of action runs, so queued and persistent actions survive a restart of the client and a loss of the network.
/// Finished runs stay until the MES confirmed their report and they are older than the retention time.
/// </summary>
public sealed class IntegratorStore : IDisposable
{
    private const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";
    private readonly SqliteConnection _connection;
    private readonly Lock _lock = new();

    public IntegratorStore(IOptions<EdgeGatewayOptions> options)
        : this(Path.Combine(options.Value.DataDirectory, "integrator.db"))
    {
    }

    public IntegratorStore(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        _connection = new SqliteConnection($"Data Source={databasePath}");
        _connection.Open();
        Execute("PRAGMA journal_mode=WAL;");
        Execute("""
            CREATE TABLE IF NOT EXISTS Runs (
                RunId TEXT PRIMARY KEY,
                GroupId TEXT NOT NULL,
                ActionId TEXT NOT NULL,
                GroupCode TEXT NOT NULL,
                ActionCode TEXT NOT NULL,
                Sequence INTEGER NOT NULL,
                Type INTEGER NOT NULL,
                ParametersJson TEXT NOT NULL,
                Trigger INTEGER NOT NULL,
                TriggerTagId TEXT NULL,
                QueueName TEXT NULL,
                IsPersistent INTEGER NOT NULL,
                MaximumAttempts INTEGER NOT NULL,
                RetryDelaySeconds INTEGER NOT NULL,
                SnapshotJson TEXT NOT NULL,
                Status INTEGER NOT NULL,
                Attempts INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL,
                NextAttemptAtUtc TEXT NOT NULL,
                StartedAtUtc TEXT NULL,
                CompletedAtUtc TEXT NULL,
                Error TEXT NULL,
                Result TEXT NULL,
                IsReported INTEGER NOT NULL DEFAULT 0);
            CREATE INDEX IF NOT EXISTS IX_Runs_Status ON Runs (Status, NextAttemptAtUtc);
            """);
    }

    public void Add(IReadOnlyList<EdgeActionRun> runs)
    {
        lock (_lock)
        {
            using var transaction = _connection.BeginTransaction();
            foreach (var run in runs)
            {
                using var command = _connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    INSERT OR REPLACE INTO Runs (
                        RunId, GroupId, ActionId, GroupCode, ActionCode, Sequence, Type, ParametersJson, Trigger,
                        TriggerTagId, QueueName, IsPersistent, MaximumAttempts, RetryDelaySeconds, SnapshotJson, Status,
                        Attempts, CreatedAtUtc, NextAttemptAtUtc, StartedAtUtc, CompletedAtUtc, Error, Result, IsReported)
                    VALUES (
                        $runId, $groupId, $actionId, $groupCode, $actionCode, $sequence, $type, $parameters, $trigger,
                        $triggerTagId, $queueName, $isPersistent, $maximumAttempts, $retryDelay, $snapshot, $status,
                        $attempts, $createdAt, $nextAttemptAt, $startedAt, $completedAt, $error, $result, $isReported);
                    """;
                Bind(command, run);
                command.ExecuteNonQuery();
            }
            transaction.Commit();
        }
    }

    public void Update(EdgeActionRun run)
    {
        Add([run]);
    }

    /// <summary>Waiting runs that are due, oldest first.</summary>
    public IReadOnlyList<EdgeActionRun> LoadDue(DateTimeOffset nowUtc, int maximumCount)
    {
        return Query(
            "WHERE Status = $status AND NextAttemptAtUtc <= $now ORDER BY CreatedAtUtc, Sequence LIMIT $take",
            command =>
            {
                command.Parameters.AddWithValue("$status", (int)ActionExecutionStatus.Pending);
                command.Parameters.AddWithValue("$now", Format(nowUtc));
                command.Parameters.AddWithValue("$take", maximumCount);
            });
    }

    /// <summary>
    /// The run of each synchronization queue that may go next: the oldest unfinished run of the queue. Runs of one
    /// queue are carried out one at a time, in the order they were raised.
    /// </summary>
    public IReadOnlyDictionary<string, Guid> OldestUnfinishedRunByQueue()
    {
        var oldestRunByQueue = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = """
                SELECT QueueName, RunId FROM Runs
                WHERE QueueName IS NOT NULL AND Status IN ($pending, $running)
                ORDER BY CreatedAtUtc, Sequence;
                """;
            command.Parameters.AddWithValue("$pending", (int)ActionExecutionStatus.Pending);
            command.Parameters.AddWithValue("$running", (int)ActionExecutionStatus.Running);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var queueName = reader.GetString(0);
                if (!oldestRunByQueue.ContainsKey(queueName))
                {
                    oldestRunByQueue[queueName] = Guid.Parse(reader.GetString(1));
                }
            }
        }
        return oldestRunByQueue;
    }

    /// <summary>A run that was running when the client stopped did not finish; it is tried again.</summary>
    public int RequeueInterruptedRuns(DateTimeOffset nowUtc)
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = """
                UPDATE Runs SET Status = $pending, NextAttemptAtUtc = $now WHERE Status = $running;
                """;
            command.Parameters.AddWithValue("$pending", (int)ActionExecutionStatus.Pending);
            command.Parameters.AddWithValue("$running", (int)ActionExecutionStatus.Running);
            command.Parameters.AddWithValue("$now", Format(nowUtc));
            return command.ExecuteNonQuery();
        }
    }

    /// <summary>Waiting runs of non-persistent actions that waited too long are dropped.</summary>
    public int AbandonStaleRuns(DateTimeOffset createdBeforeUtc, DateTimeOffset nowUtc, string reason)
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = """
                UPDATE Runs SET Status = $abandoned, CompletedAtUtc = $now, Error = $reason
                WHERE Status = $pending AND IsPersistent = 0 AND CreatedAtUtc < $cutoff;
                """;
            command.Parameters.AddWithValue("$abandoned", (int)ActionExecutionStatus.Abandoned);
            command.Parameters.AddWithValue("$pending", (int)ActionExecutionStatus.Pending);
            command.Parameters.AddWithValue("$now", Format(nowUtc));
            command.Parameters.AddWithValue("$reason", reason);
            command.Parameters.AddWithValue("$cutoff", Format(createdBeforeUtc));
            return command.ExecuteNonQuery();
        }
    }

    /// <summary>Finished runs the MES has not confirmed yet.</summary>
    public IReadOnlyList<EdgeActionRun> LoadUnreportedFinishedRuns(int maximumCount)
    {
        return Query(
            "WHERE Status IN ($succeeded, $failed, $abandoned) AND IsReported = 0 ORDER BY CompletedAtUtc LIMIT $take",
            command =>
            {
                command.Parameters.AddWithValue("$succeeded", (int)ActionExecutionStatus.Succeeded);
                command.Parameters.AddWithValue("$failed", (int)ActionExecutionStatus.Failed);
                command.Parameters.AddWithValue("$abandoned", (int)ActionExecutionStatus.Abandoned);
                command.Parameters.AddWithValue("$take", maximumCount);
            });
    }

    public void MarkReported(IEnumerable<Guid> runIds)
    {
        lock (_lock)
        {
            using var transaction = _connection.BeginTransaction();
            foreach (var runId in runIds)
            {
                using var command = _connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "UPDATE Runs SET IsReported = 1 WHERE RunId = $runId;";
                command.Parameters.AddWithValue("$runId", runId.ToString());
                command.ExecuteNonQuery();
            }
            transaction.Commit();
        }
    }

    /// <summary>Removes finished runs the MES has confirmed once they are older than the retention time.</summary>
    public int PurgeReportedRuns(DateTimeOffset completedBeforeUtc)
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = """
                DELETE FROM Runs WHERE IsReported = 1 AND CompletedAtUtc IS NOT NULL AND CompletedAtUtc < $cutoff;
                """;
            command.Parameters.AddWithValue("$cutoff", Format(completedBeforeUtc));
            return command.ExecuteNonQuery();
        }
    }

    /// <summary>Removes runs from the queue (finished runs, and optionally runs that still wait). Returns the count.</summary>
    public int Purge(bool includeWaiting)
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = includeWaiting
                ? "DELETE FROM Runs WHERE Status <> $running;"
                : "DELETE FROM Runs WHERE Status NOT IN ($running, $pending);";
            command.Parameters.AddWithValue("$running", (int)ActionExecutionStatus.Running);
            command.Parameters.AddWithValue("$pending", (int)ActionExecutionStatus.Pending);
            return command.ExecuteNonQuery();
        }
    }

    public int CountWithStatus(ActionExecutionStatus status)
    {
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Runs WHERE Status = $status;";
            command.Parameters.AddWithValue("$status", (int)status);
            return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
    }

    public EdgeActionRun? Find(Guid runId)
    {
        var runs = Query("WHERE RunId = $runId", command => command.Parameters.AddWithValue("$runId", runId.ToString()));
        return runs.Count == 0 ? null : runs[0];
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _connection.Dispose();
        }
    }

    // ---- helpers --------------------------------------------------------------------------------

    private List<EdgeActionRun> Query(string whereAndOrder, Action<SqliteCommand> bind)
    {
        var runs = new List<EdgeActionRun>();
        lock (_lock)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = """
                SELECT RunId, GroupId, ActionId, GroupCode, ActionCode, Sequence, Type, ParametersJson, Trigger,
                       TriggerTagId, QueueName, IsPersistent, MaximumAttempts, RetryDelaySeconds, SnapshotJson, Status,
                       Attempts, CreatedAtUtc, NextAttemptAtUtc, StartedAtUtc, CompletedAtUtc, Error, Result, IsReported
                FROM Runs
                """ + " " + whereAndOrder + ";";
            bind(command);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                runs.Add(ReadRun(reader));
            }
        }
        return runs;
    }

    private static EdgeActionRun ReadRun(SqliteDataReader reader)
    {
        return new EdgeActionRun
        {
            RunId = Guid.Parse(reader.GetString(0)),
            GroupId = Guid.Parse(reader.GetString(1)),
            ActionId = Guid.Parse(reader.GetString(2)),
            GroupCode = reader.GetString(3),
            ActionCode = reader.GetString(4),
            Sequence = reader.GetInt32(5),
            Type = (ActionType)reader.GetInt32(6),
            ParametersJson = reader.GetString(7),
            Trigger = (ActionTrigger)reader.GetInt32(8),
            TriggerTagId = reader.IsDBNull(9) ? null : Guid.Parse(reader.GetString(9)),
            QueueName = reader.IsDBNull(10) ? null : reader.GetString(10),
            IsPersistent = reader.GetInt32(11) != 0,
            MaximumAttempts = reader.GetInt32(12),
            RetryDelaySeconds = reader.GetInt32(13),
            SnapshotJson = reader.GetString(14),
            Status = (ActionExecutionStatus)reader.GetInt32(15),
            Attempts = reader.GetInt32(16),
            CreatedAtUtc = Parse(reader.GetString(17)),
            NextAttemptAtUtc = Parse(reader.GetString(18)),
            StartedAtUtc = reader.IsDBNull(19) ? null : Parse(reader.GetString(19)),
            CompletedAtUtc = reader.IsDBNull(20) ? null : Parse(reader.GetString(20)),
            Error = reader.IsDBNull(21) ? null : reader.GetString(21),
            Result = reader.IsDBNull(22) ? null : reader.GetString(22),
            IsReported = reader.GetInt32(23) != 0,
        };
    }

    private static void Bind(SqliteCommand command, EdgeActionRun run)
    {
        command.Parameters.AddWithValue("$runId", run.RunId.ToString());
        command.Parameters.AddWithValue("$groupId", run.GroupId.ToString());
        command.Parameters.AddWithValue("$actionId", run.ActionId.ToString());
        command.Parameters.AddWithValue("$groupCode", run.GroupCode);
        command.Parameters.AddWithValue("$actionCode", run.ActionCode);
        command.Parameters.AddWithValue("$sequence", run.Sequence);
        command.Parameters.AddWithValue("$type", (int)run.Type);
        command.Parameters.AddWithValue("$parameters", run.ParametersJson);
        command.Parameters.AddWithValue("$trigger", (int)run.Trigger);
        command.Parameters.AddWithValue("$triggerTagId", run.TriggerTagId?.ToString() ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$queueName", run.QueueName ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$isPersistent", run.IsPersistent ? 1 : 0);
        command.Parameters.AddWithValue("$maximumAttempts", run.MaximumAttempts);
        command.Parameters.AddWithValue("$retryDelay", run.RetryDelaySeconds);
        command.Parameters.AddWithValue("$snapshot", run.SnapshotJson);
        command.Parameters.AddWithValue("$status", (int)run.Status);
        command.Parameters.AddWithValue("$attempts", run.Attempts);
        command.Parameters.AddWithValue("$createdAt", Format(run.CreatedAtUtc));
        command.Parameters.AddWithValue("$nextAttemptAt", Format(run.NextAttemptAtUtc));
        command.Parameters.AddWithValue("$startedAt", run.StartedAtUtc is { } started ? Format(started) : DBNull.Value);
        command.Parameters.AddWithValue("$completedAt", run.CompletedAtUtc is { } completed ? Format(completed) : DBNull.Value);
        command.Parameters.AddWithValue("$error", run.Error ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$result", run.Result ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$isReported", run.IsReported ? 1 : 0);
    }

    private static string Format(DateTimeOffset time)
    {
        return time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset Parse(string text)
    {
        return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }

    private void Execute(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
