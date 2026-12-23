using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.ReasonCodes;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.ReasonCodes;

/// <summary>Settings of the reason code module (configuration section "ReasonCodes").</summary>
public sealed class ReasonCodeOptions
{
    public const string Section = "ReasonCodes";

    /// <summary>
    /// Contexts in which a reason code must be chosen (for example "ScrapReport", "MachineDowntime"). Where a
    /// context is not listed the code stays optional, so existing screens and integrations keep working.
    /// </summary>
    public List<string> RequiredContexts { get; set; } = [];

    /// <summary>Run the housekeeping in this host (enable it in exactly one host, by default the API).</summary>
    public bool RunHousekeeping { get; set; } = true;

    public int HousekeepingIntervalSeconds { get; set; } = 900;

    /// <summary>Recorded reasons stay this many days in the live database (PDS) before they move to the historical database (ODS).</summary>
    public int LiveUsageDays { get; set; } = 365;

    public int ArchiveBatchSize { get; set; } = 5000;

    public bool IsRequired(ReasonContext context)
    {
        return RequiredContexts.Any(text => string.Equals(text, context.ToString(), StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// The shared entry point for reasons (see <see cref="IReasonCodeRecorder"/>). Checks the chosen code, stores one
/// <see cref="ReasonCodeUsage"/> per event and lets the quality module react to the code.
/// </summary>
internal sealed class ReasonCodeRecorder(
    IApplicationDbContext db,
    IAccessGuard guard,
    IClock clock,
    IReasonQualityActions qualityActions,
    IOptions<ReasonCodeOptions> options) : IReasonCodeRecorder
{
    private const int LongestStoredReason = 190;

    public async Task<ReasonResolution> RecordAsync(ReasonCapture capture, CancellationToken cancellationToken = default)
    {
        var codeText = capture.ReasonCode?.Trim();
        var freeText = string.IsNullOrWhiteSpace(capture.FreeText) ? null : capture.FreeText.Trim();
        if (string.IsNullOrEmpty(codeText))
        {
            if (options.Value.IsRequired(capture.Context))
            {
                throw new ValidationFailedException("reasonCode", $"Choose a reason code ({Describe(capture.Context)}).");
            }
            return new ReasonResolution(null, freeText, null);
        }

        var normalizedCode = codeText.ToUpperInvariant();
        var reasonCode = await db.ReasonCodes
            .FirstOrDefaultAsync(existing => existing.Code == normalizedCode, cancellationToken)
            ?? throw new ValidationFailedException("reasonCode", $"Reason code '{codeText}' does not exist.");
        if (!reasonCode.IsActive)
        {
            throw new ValidationFailedException("reasonCode", $"Reason code {reasonCode.Code} is retired. Choose another one.");
        }
        if (!reasonCode.AppliesTo(capture.Context))
        {
            throw new ValidationFailedException(
                "reasonCode",
                $"Reason code {reasonCode.Code} cannot be used here ({Describe(capture.Context)}).");
        }
        if (reasonCode.RequiresComment && freeText is null)
        {
            throw new ValidationFailedException("reasonComment", $"Reason code {reasonCode.Code} needs a comment.");
        }

        string? parentCode = null;
        if (reasonCode.ParentId is { } parentId)
        {
            parentCode = await db.ReasonCodes
                .Where(parent => parent.Id == parentId)
                .Select(parent => parent.Code)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var usage = new ReasonCodeUsage(reasonCode, capture.Context, clock.UtcNow, guard.ActorName);
        usage.SetParentCode(parentCode);
        usage.SetEventFacts(capture.Facts with { Comment = freeText });
        db.ReasonCodeUsages.Add(usage);

        Guid? nonconformanceId = null;
        // Quality's own contexts already are the quality case: nothing more is raised for them.
        var isQualityContext = capture.Context is ReasonContext.NonconformanceReport or ReasonContext.InspectionDecision;
        if (!isQualityContext && reasonCode.TriggersQualityAction(capture.Facts.Quantity))
        {
            nonconformanceId = await qualityActions.RaiseFromReasonAsync(
                new ReasonQualityTrigger(reasonCode, capture.Context, freeText, capture.Facts),
                cancellationToken);
            if (nonconformanceId is { } raisedId)
            {
                usage.LinkNonconformance(raisedId);
            }
        }

        var text = freeText is null ? reasonCode.Name : $"{reasonCode.Name}: {freeText}";
        if (text.Length > LongestStoredReason)
        {
            text = text[..LongestStoredReason];
        }
        return new ReasonResolution(reasonCode.Id, text, nonconformanceId);
    }

    private static string Describe(ReasonContext context)
    {
        return context switch
        {
            ReasonContext.ScrapReport => "scrap in a production report",
            ReasonContext.ReworkReport => "rework in a production report",
            ReasonContext.OrderHold => "putting an order on hold",
            ReasonContext.OrderCancel => "cancelling an order",
            ReasonContext.OrderShortClose => "completing an order short",
            ReasonContext.OperationPause => "pausing an operation",
            ReasonContext.MachineDowntime => "machine downtime",
            ReasonContext.LotStatusChange => "changing the status of a material lot",
            ReasonContext.MaintenanceHold => "putting a maintenance work order on hold",
            ReasonContext.MaintenanceCancel => "cancelling a maintenance work order",
            ReasonContext.NonconformanceReport => "reporting a nonconformance",
            ReasonContext.InspectionDecision => "an inspection decision",
            ReasonContext.ModelDefect => "a defect recorded on a 3D model",
            _ => context.ToString(),
        };
    }
}
