using System.Text;
using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Quality;
using MES.Domain.ReasonCodes;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.ReasonCodes;

public interface ILegacyReasonImporter
{
    /// <summary>
    /// Turns the free-text scrap reasons of old production reports into catalog codes and recorded events, so
    /// history can be ranked next to new data. Nothing is changed or removed in the old reports. Safe to repeat.
    /// </summary>
    Task<LegacyImportResult> ImportScrapHistoryAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Free-text scrap reasons become codes named like the text (code "SCRAP-" and a short form of the text). They are
/// created retired, so pickers do not offer them, and the quality manager can reactivate, rename or ignore them.
/// </summary>
internal sealed class LegacyReasonImporter(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock) : ILegacyReasonImporter
{
    private const string SourceType = "ProductionConfirmation";
    private const int LongestCodeSuffix = 30;

    public async Task<LegacyImportResult> ImportScrapHistoryAsync(CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.ReasonCodes.Manage, cancellationToken);
        var scrapReports = await db.ProductionOrders
            .AsNoTracking()
            .SelectMany(order => order.Confirmations.Select(confirmation => new
            {
                ConfirmationId = confirmation.Id,
                order.Id,
                order.PlantId,
                confirmation.MachineId,
                confirmation.OperationId,
                confirmation.ScrapQuantity,
                confirmation.ScrapReason,
                confirmation.ConfirmedAtUtc,
                confirmation.ConfirmedBy,
                confirmation.ReversalOfId,
                confirmation.ScrapReasonCodeId,
            }))
            .Where(confirmation => confirmation.ScrapQuantity > 0
                && confirmation.ScrapReason != null
                && confirmation.ReversalOfId == null
                && confirmation.ScrapReasonCodeId == null)
            .ToListAsync(cancellationToken);

        var importedIds = (await db.ReasonCodeUsages
            .AsNoTracking()
            .Where(usage => usage.SourceType == SourceType)
            .Select(usage => usage.SourceId)
            .ToListAsync(cancellationToken))
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .ToHashSet();
        var existingCodes = await db.ReasonCodes.ToListAsync(cancellationToken);
        var codeByCodeText = existingCodes.ToDictionary(reasonCode => reasonCode.Code, StringComparer.OrdinalIgnoreCase);
        var codeByName = existingCodes
            .Where(reasonCode => reasonCode.Category == ReasonCategory.Scrap)
            .GroupBy(reasonCode => reasonCode.Name.Trim().ToUpperInvariant())
            .ToDictionary(group => group.Key, group => group.First());

        var codesCreated = 0;
        var usagesCreated = 0;
        var alreadyImported = 0;
        var now = clock.UtcNow;
        foreach (var report in scrapReports.OrderBy(report => report.ConfirmedAtUtc))
        {
            if (importedIds.Contains(report.ConfirmationId))
            {
                alreadyImported++;
                continue;
            }
            var reasonText = report.ScrapReason!.Trim();
            if (!codeByName.TryGetValue(reasonText.ToUpperInvariant(), out var reasonCode))
            {
                var newCodeText = UniqueCode(reasonText, codeByCodeText);
                reasonCode = new ReasonCode(newCodeText, reasonText.Length > 200 ? reasonText[..200] : reasonText, ReasonCategory.Scrap, [ReasonContext.ScrapReport]);
                reasonCode.Update(reasonCode.Name, ReasonCategory.Scrap, [ReasonContext.ScrapReport], "Imported from free text of old production reports.", DefectSeverity.Minor, false, null);
                reasonCode.Retire(now);
                db.ReasonCodes.Add(reasonCode);
                codeByCodeText[reasonCode.Code] = reasonCode;
                codeByName[reasonText.ToUpperInvariant()] = reasonCode;
                codesCreated++;
            }
            var usage = new ReasonCodeUsage(reasonCode, ReasonContext.ScrapReport, report.ConfirmedAtUtc, report.ConfirmedBy);
            usage.SetEventFacts(new ReasonEventFacts(
                Comment: reasonText,
                Quantity: report.ScrapQuantity,
                PlantId: report.PlantId,
                ProductionOrderId: report.Id,
                OrderOperationId: report.OperationId,
                MachineId: report.MachineId,
                SourceType: SourceType,
                SourceId: report.ConfirmationId));
            db.ReasonCodeUsages.Add(usage);
            usagesCreated++;
        }
        if (codesCreated > 0 || usagesCreated > 0)
        {
            audit.Record(
                AuditAction.BusinessEvent,
                nameof(ReasonCode),
                "legacy-scrap",
                $"Old scrap reasons imported: {codesCreated} codes, {usagesCreated} events");
            await db.SaveChangesAsync(cancellationToken);
        }
        return new LegacyImportResult(codesCreated, usagesCreated, alreadyImported);
    }

    private static string UniqueCode(string reasonText, IReadOnlyDictionary<string, ReasonCode> usedCodes)
    {
        var builder = new StringBuilder("SCRAP-");
        foreach (var character in reasonText.ToUpperInvariant())
        {
            if (builder.Length - 6 >= LongestCodeSuffix)
            {
                break;
            }
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder[^1] != '-')
            {
                builder.Append('-');
            }
        }
        var baseCode = builder.ToString().TrimEnd('-');
        if (baseCode == "SCRAP")
        {
            baseCode = "SCRAP-TEXT";
        }
        var code = baseCode;
        var counter = 2;
        while (usedCodes.ContainsKey(code))
        {
            code = $"{baseCode}-{counter++}";
        }
        return code;
    }
}
