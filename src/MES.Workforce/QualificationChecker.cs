using MES.Application.Abstractions;
using MES.Domain.Workforce;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Workforce;

/// <summary>
/// Decides whether an operator may perform work that needs a skill. A skill is controlled when it is defined in the
/// skill catalog and active; work that needs an uncontrolled skill code is not checked (so qualification control can
/// be switched on skill by skill). For a controlled skill the operator needs an active, unexpired qualification of
/// level Qualified or higher, plant-wide or for the operation's work center.
/// </summary>
internal sealed class QualificationChecker(IApplicationDbContext dbContext, IClock clock)
{
    public async Task<bool> IsControlledAsync(string skillCode, CancellationToken cancellationToken)
    {
        return await dbContext.Skills
            .AsNoTracking()
            .AnyAsync(skill => skill.Code == skillCode && skill.IsActive, cancellationToken);
    }

    /// <summary>Why the operator may not do the work, or null when they may.</summary>
    public async Task<string?> ProblemAsync(
        string skillCode,
        Guid? operatorId,
        Guid? workCenterId,
        CancellationToken cancellationToken)
    {
        var skill = await dbContext.Skills
            .AsNoTracking()
            .FirstOrDefaultAsync(existing => existing.Code == skillCode && existing.IsActive, cancellationToken);
        if (skill is null)
        {
            return null;
        }
        if (operatorId is not { } operatorIdValue)
        {
            return $"The operation needs skill {skill.Code} ({skill.Name}); choose a qualified operator.";
        }
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var qualifications = await dbContext.OperatorQualifications
            .AsNoTracking()
            .Where(qualification => qualification.OperatorId == operatorIdValue && qualification.SkillId == skill.Id)
            .ToListAsync(cancellationToken);
        if (qualifications.Any(qualification => qualification.AllowsWork(today, workCenterId)))
        {
            return null;
        }
        var employeeNumber = await dbContext.Operators
            .AsNoTracking()
            .Where(@operator => @operator.Id == operatorIdValue)
            .Select(@operator => @operator.EmployeeNumber)
            .FirstOrDefaultAsync(cancellationToken) ?? "?";
        var reason = DescribeMissingQualification(qualifications, today, workCenterId);
        return $"Operator {employeeNumber} is not qualified for skill {skill.Code} ({reason}).";
    }

    internal static string DescribeMissingQualification(
        IReadOnlyList<OperatorQualification> qualifications,
        DateOnly today,
        Guid? workCenterId)
    {
        if (qualifications.Count == 0)
        {
            return "no qualification";
        }
        if (qualifications.All(qualification => qualification.Status == QualificationStatus.Revoked))
        {
            return "qualification revoked";
        }
        var activeQualifications = qualifications
            .Where(qualification => qualification.Status == QualificationStatus.Active)
            .ToList();
        if (activeQualifications.All(qualification => qualification.IsExpired(today)))
        {
            var latestExpiry = activeQualifications.Max(qualification => qualification.ValidUntil);
            return $"qualification expired on {latestExpiry:yyyy-MM-dd}";
        }
        if (activeQualifications.All(qualification => qualification.Level < QualificationLevel.Qualified))
        {
            return "still a trainee";
        }
        if (activeQualifications.All(qualification => qualification.WorkCenterId is not null && qualification.WorkCenterId != workCenterId))
        {
            return "qualified only at another work center";
        }
        return "qualification not valid";
    }
}

/// <summary>Workforce check of production execution: the operator must be qualified for the operation's skill.</summary>
internal sealed class WorkforceReadinessCheck(QualificationChecker qualificationChecker) : IOperationReadinessCheck
{
    public async Task<IReadOnlyList<string>> ProblemsAsync(
        OperationResourceContext context,
        CancellationToken cancellationToken = default)
    {
        var skillCode = context.Operation.SkillCode;
        if (context.IsPreview || string.IsNullOrWhiteSpace(skillCode))
        {
            return [];
        }
        var problem = await qualificationChecker.ProblemAsync(
            skillCode,
            context.OperatorId,
            context.Operation.WorkCenterId,
            cancellationToken);
        if (problem is null)
        {
            return [];
        }
        return [problem];
    }
}
