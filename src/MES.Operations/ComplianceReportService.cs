using MES.Application.Abstractions;
using MES.Domain.Audit;
using MES.Domain.Containment;
using MES.Domain.Security;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Operations;

public interface IComplianceReportService
{
    Task<Part11ReportDto> Part11Async(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default);
    Task<DataSubjectReportDto> DataSubjectAsync(string userName, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reports for auditors. The Part 11 summary shows how much was recorded in the audit trail, who signed what, whether
/// the signature chains are intact and what happened around sign-in. The data subject report shows where the records
/// of one person are kept and exports their audit trail. Nothing is erased: manufacturing records must stay traceable.
/// </summary>
internal sealed class ComplianceReportService(IApplicationDbContext db, IAccessGuard guard, IAuditTrail audit, IClock clock) : IComplianceReportService
{
    private const int MaxExportedEntries = 1000;

    public async Task<Part11ReportDto> Part11Async(DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Compliance.Read, cancellationToken);
        var now = clock.UtcNow;
        var from = fromUtc ?? now.AddDays(-30);
        var to = toUtc ?? now;
        if (to < from)
        {
            throw new Application.Common.ValidationFailedException("toUtc", "The end of the period is before its start.");
        }

        var entries = db.AuditEntries.AsNoTracking().Where(entry => entry.OccurredAtUtc >= from && entry.OccurredAtUtc <= to);
        var auditTotal = await entries.CountAsync(cancellationToken);
        var byAction = (await entries.GroupBy(entry => entry.Action).Select(group => new { group.Key, Count = group.Count() }).ToListAsync(cancellationToken))
            .Select(row => new CountByNameDto(row.Key.ToString(), row.Count)).OrderByDescending(row => row.Count).ToList();
        var byUser = (await entries.GroupBy(entry => entry.UserName ?? "(system)").Select(group => new { group.Key, Count = group.Count() }).ToListAsync(cancellationToken))
            .Select(row => new CountByNameDto(row.Key, row.Count)).OrderByDescending(row => row.Count).Take(20).ToList();

        var signatures = await db.ElectronicSignatures.AsNoTracking()
            .Where(signature => signature.SignedAtUtc >= from && signature.SignedAtUtc <= to)
            .ToListAsync(cancellationToken);
        var byMeaning = signatures.GroupBy(signature => signature.Meaning.ToString())
            .Select(group => new CountByNameDto(group.Key, group.Count())).OrderByDescending(row => row.Count).ToList();
        var chain = await CheckSignatureChainsAsync(cancellationToken);

        var attempts = db.LoginAttempts.AsNoTracking().Where(attempt => attempt.OccurredAtUtc >= from && attempt.OccurredAtUtc <= to);
        var successful = await attempts.CountAsync(attempt => attempt.Result == LoginResult.Succeeded, cancellationToken);
        var lockedOut = await attempts.CountAsync(attempt => attempt.Result == LoginResult.LockedOut, cancellationToken);
        var failed = await attempts.CountAsync(attempt => attempt.Result != LoginResult.Succeeded && attempt.Result != LoginResult.MfaRequired, cancellationToken);
        var sessions = await db.UserSessions.AsNoTracking().CountAsync(session => session.CreatedAtUtc >= from && session.CreatedAtUtc <= to, cancellationToken);

        var findings = new List<string>();
        if (!chain.IsIntact)
        {
            findings.Add($"{chain.BrokenLinks} electronic signature(s) have a broken hash link or were changed after signing. Investigate before relying on these records.");
        }
        if (auditTotal == 0)
        {
            findings.Add("The audit trail has no entries in this period.");
        }
        if (failed > 0 && successful > 0 && failed > successful)
        {
            findings.Add($"More failed sign-ins ({failed}) than successful ones ({successful}); check for password guessing.");
        }
        if (lockedOut > 0)
        {
            findings.Add($"{lockedOut} sign-in(s) were refused because the account was locked.");
        }
        if (findings.Count == 0)
        {
            findings.Add("No findings in this period.");
        }

        audit.Record(AuditAction.BusinessEvent, "ComplianceReport", "Part11", $"Part 11 report viewed for {from:yyyy-MM-dd} to {to:yyyy-MM-dd}");
        await db.SaveChangesAsync(cancellationToken);
        return new Part11ReportDto(from, to, auditTotal, byAction, byUser, byMeaning, chain, successful, failed, lockedOut, sessions, findings);
    }

    public async Task<DataSubjectReportDto> DataSubjectAsync(string userName, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Compliance.Read, cancellationToken);
        var name = (userName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            throw new Application.Common.ValidationFailedException("userName", "Enter the user name of the person.");
        }

        var holding = new List<CountByNameDto>
        {
            new("Audit trail entries", await db.AuditEntries.CountAsync(entry => entry.UserName == name, cancellationToken)),
            new("Sign-in attempts", await db.LoginAttempts.CountAsync(attempt => attempt.UserName == name, cancellationToken)),
            new("Electronic signatures", await db.ElectronicSignatures.CountAsync(signature => signature.SignerUserName == name, cancellationToken)),
            new("Time and labor records", await db.AttendanceRecords.CountAsync(record => record.UserName == name, cancellationToken)),
            new("Dispensing weighings", await db.DispensingRecords.CountAsync(record => record.WeighedBy == name || record.VerifiedBy == name, cancellationToken)),
            new("Containment cases opened", await db.ContainmentCases.CountAsync(containment => containment.OpenedBy == name, cancellationToken)),
            new("Containment actions done", await db.ContainmentActions.CountAsync(action => action.CompletedBy == name, cancellationToken)),
            new("Issue comments", await db.IssueComments.CountAsync(comment => comment.Author == name, cancellationToken)),
        };

        var total = await db.AuditEntries.CountAsync(entry => entry.UserName == name, cancellationToken);
        var trail = (await db.AuditEntries.AsNoTracking()
                .Where(entry => entry.UserName == name)
                .OrderByDescending(entry => entry.OccurredAtUtc)
                .Take(MaxExportedEntries)
                .ToListAsync(cancellationToken))
            .Select(entry => new DataSubjectEntryDto(entry.OccurredAtUtc, entry.Action.ToString(), entry.EntityType, entry.EntityId, entry.Reason))
            .ToList();

        audit.Record(AuditAction.SecurityEvent, "ComplianceReport", "DataSubject", $"Data subject report created for {name}");
        await db.SaveChangesAsync(cancellationToken);
        return new DataSubjectReportDto(
            name,
            clock.UtcNow,
            holding,
            trail,
            total,
            "Manufacturing, quality and audit records that name a person are kept for traceability and legal retention (for example batch records and signatures). They are not deleted on request; to limit use, deactivate the account. Ask the data protection officer before any anonymization.");
    }

    private async Task<SignatureChainDto> CheckSignatureChainsAsync(CancellationToken cancellationToken)
    {
        var all = await db.ElectronicSignatures.AsNoTracking()
            .OrderBy(signature => signature.SignedAtUtc).ThenBy(signature => signature.Id)
            .ToListAsync(cancellationToken);
        var broken = 0;
        foreach (var chain in all.GroupBy(signature => new { signature.EntityType, signature.EntityId }))
        {
            string? previousHash = null;
            foreach (var signature in chain)
            {
                if (!signature.IsIntact || signature.PreviousSignatureHash != previousHash)
                {
                    broken++;
                }
                previousHash = signature.SignatureHash;
            }
        }
        return new SignatureChainDto(all.Count, broken, broken == 0);
    }
}
