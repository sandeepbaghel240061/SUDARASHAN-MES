namespace MES.Licensing;

/// <summary>Everything the evaluator needs to decide; kept apart from files and clocks so that it can be tested.</summary>
public sealed class LicenceEvaluationInput
{
    public DateTimeOffset NowUtc { get; init; }
    public bool HasLicenceFile { get; init; }
    public LicenceVerification? Verification { get; init; }
    /// <summary>Explanation when a licence file exists but could not be checked at all (no authority key, unreadable file).</summary>
    public string UncheckableReason { get; init; } = "";
    public string InstallationId { get; init; } = "";
    public DateTimeOffset TrialStartedUtc { get; init; }
    public bool IsDevelopmentEnvironment { get; init; }
    public string AuthorityFingerprint { get; init; } = "";
}

/// <summary>
/// The licence rules in one place. Principles: a licence that has ended never deletes or hides data (the installation
/// becomes read only after a grace period); a missing or unusable licence gives a trial, not a lock-out; a development
/// machine is never locked.
/// </summary>
public static class LicenceEvaluator
{
    public const int TrialDays = 60;
    public const int ExpiryWarningDays = 30;
    public const int TrialMaxActiveUsers = 25;
    public const int TrialMaxPlants = 3;
    public const int TrialMaxMachines = 25;

    private static readonly IReadOnlySet<string> AllLicensableCodes =
        new HashSet<string>(LicenceFeatures.Licensable.Select(feature => feature.Code), StringComparer.OrdinalIgnoreCase);

    public static LicenceStatus Evaluate(LicenceEvaluationInput input)
    {
        var problem = "";
        if (input.HasLicenceFile)
        {
            if (!string.IsNullOrEmpty(input.UncheckableReason))
            {
                problem = input.UncheckableReason;
            }
            else if (input.Verification is { IsValid: false } failed)
            {
                problem = failed.Message;
            }
            else if (input.Verification is { IsValid: true, Payload: { } payload })
            {
                problem = CheckPayload(payload, input);
                if (problem.Length == 0)
                {
                    return EvaluateLicence(payload, input);
                }
            }
        }
        return EvaluateWithoutLicence(input, problem);
    }

    private static string CheckPayload(LicencePayload payload, LicenceEvaluationInput input)
    {
        if (!string.IsNullOrWhiteSpace(payload.InstallationId)
            && !string.Equals(payload.InstallationId.Trim(), input.InstallationId, StringComparison.OrdinalIgnoreCase))
        {
            return $"The licence was issued for another installation ({payload.InstallationId}). This installation is {input.InstallationId}.";
        }
        if (payload.ValidFromUtc > input.NowUtc.AddDays(1))
        {
            return $"The licence is valid from {payload.ValidFromUtc:yyyy-MM-dd}; it has not started yet.";
        }
        return "";
    }

    private static LicenceStatus EvaluateLicence(LicencePayload payload, LicenceEvaluationInput input)
    {
        var features = new HashSet<string>(
            payload.Features.Where(code => AllLicensableCodes.Contains(code)),
            StringComparer.OrdinalIgnoreCase);
        var customerName = payload.Customer.Name;
        var until = payload.ValidUntilUtc;
        var graceDays = Math.Max(0, payload.GraceDays);

        LicenceState state;
        LicenceMode mode;
        string title;
        string message;
        int? daysLeft = until is null ? null : (int)Math.Floor((until.Value - input.NowUtc).TotalDays);

        if (until is null || until.Value > input.NowUtc)
        {
            if (until is not null && daysLeft <= ExpiryWarningDays)
            {
                state = LicenceState.LicensedExpiresSoon;
                title = "Licence ends soon";
                message = $"The licence for {customerName} ends on {until.Value:yyyy-MM-dd} ({Math.Max(daysLeft ?? 0, 0)} days left). Ask your supplier for a new licence and load it in the Configuration Manager.";
            }
            else
            {
                state = LicenceState.Licensed;
                title = "Licensed";
                message = until is null
                    ? $"Licensed to {customerName}, without an end date."
                    : $"Licensed to {customerName} until {until.Value:yyyy-MM-dd}.";
            }
            mode = LicenceMode.Full;
        }
        else if (input.NowUtc < until.Value.AddDays(graceDays))
        {
            state = LicenceState.Grace;
            mode = LicenceMode.Grace;
            var graceEnds = until.Value.AddDays(graceDays);
            title = "Licence has ended (grace period)";
            message = $"The licence for {customerName} ended on {until.Value:yyyy-MM-dd}. Everything still works until {graceEnds:yyyy-MM-dd}; after that the data can be read but not changed. Load a new licence in the Configuration Manager.";
        }
        else
        {
            state = LicenceState.Expired;
            mode = LicenceMode.ReadOnly;
            title = "Licence has ended (read only)";
            message = $"The licence for {customerName} ended on {until.Value:yyyy-MM-dd} and the grace period is over. Your data is safe and can be read and exported, but cannot be changed until a new licence is loaded in the Configuration Manager.";
        }

        if (payload.Type == LicenceType.Development)
        {
            message += " This is a development licence and is not for production use.";
        }
        else if (payload.Type == LicenceType.Evaluation)
        {
            message += " This is an evaluation licence.";
        }

        return new LicenceStatus
        {
            State = state,
            Mode = mode,
            Title = title,
            Message = message,
            CustomerName = customerName,
            LicenceId = payload.LicenceId,
            LicenceType = payload.Type,
            ValidFromUtc = payload.ValidFromUtc,
            ValidUntilUtc = until,
            DaysLeft = daysLeft,
            Features = features,
            Limits = payload.Limits,
            InstallationId = input.InstallationId,
            AuthorityFingerprint = input.AuthorityFingerprint,
            HasLicenceFile = true,
            EvaluatedAtUtc = input.NowUtc,
        };
    }

    private static LicenceStatus EvaluateWithoutLicence(LicenceEvaluationInput input, string problem)
    {
        var problemSentence = problem.Length == 0 ? "" : " The licence file on this server was not used: " + problem;

        if (input.IsDevelopmentEnvironment)
        {
            return new LicenceStatus
            {
                State = LicenceState.Development,
                Mode = LicenceMode.Full,
                Title = "Development mode",
                Message = "No valid licence is loaded; this installation runs in development mode with every module and no limits. Not for production use." + problemSentence,
                LicenceProblem = problem,
                Features = AllLicensableCodes,
                InstallationId = input.InstallationId,
                AuthorityFingerprint = input.AuthorityFingerprint,
                HasLicenceFile = input.HasLicenceFile,
                EvaluatedAtUtc = input.NowUtc,
            };
        }

        var trialEnds = input.TrialStartedUtc.AddDays(TrialDays);
        var trialLimits = new LicenceLimits
        {
            MaxActiveUsers = TrialMaxActiveUsers,
            MaxPlants = TrialMaxPlants,
            MaxMachines = TrialMaxMachines,
        };
        if (input.NowUtc < trialEnds)
        {
            var daysLeft = (int)Math.Ceiling((trialEnds - input.NowUtc).TotalDays);
            return new LicenceStatus
            {
                State = LicenceState.Trial,
                Mode = LicenceMode.Full,
                Title = "Trial",
                Message = $"No licence is loaded. The trial runs until {trialEnds:yyyy-MM-dd} ({daysLeft} days left) with every module and limited size ({TrialMaxActiveUsers} users, {TrialMaxPlants} plants, {TrialMaxMachines} machines)." + problemSentence,
                LicenceProblem = problem,
                ValidUntilUtc = trialEnds,
                DaysLeft = daysLeft,
                Features = AllLicensableCodes,
                Limits = trialLimits,
                InstallationId = input.InstallationId,
                AuthorityFingerprint = input.AuthorityFingerprint,
                HasLicenceFile = input.HasLicenceFile,
                EvaluatedAtUtc = input.NowUtc,
            };
        }

        return new LicenceStatus
        {
            State = LicenceState.TrialExpired,
            Mode = LicenceMode.ReadOnly,
            Title = "Trial has ended (read only)",
            Message = $"The trial ended on {trialEnds:yyyy-MM-dd} and no licence is loaded. Your data is safe and can be read and exported, but cannot be changed until a licence is loaded in the Configuration Manager." + problemSentence,
            LicenceProblem = problem,
            ValidUntilUtc = trialEnds,
            DaysLeft = 0,
            Features = AllLicensableCodes,
            Limits = trialLimits,
            InstallationId = input.InstallationId,
            AuthorityFingerprint = input.AuthorityFingerprint,
            HasLicenceFile = input.HasLicenceFile,
            EvaluatedAtUtc = input.NowUtc,
        };
    }
}
