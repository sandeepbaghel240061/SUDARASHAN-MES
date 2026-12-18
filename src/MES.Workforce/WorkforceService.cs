using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Workforce;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Workforce;

public interface IWorkforceService
{
    Task<IReadOnlyList<SkillDto>> SkillsAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<SkillDto> CreateSkillAsync(SkillRequest request, CancellationToken cancellationToken = default);

    Task<SkillDto> UpdateSkillAsync(Guid skillId, SkillRequest request, CancellationToken cancellationToken = default);

    Task<SkillDto> SetSkillActiveAsync(Guid skillId, bool active, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QualificationDto>> QualificationsAsync(
        QualificationFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants a qualification, or renews the existing one of the same operator, skill and work center scope
    /// (workforce.manage). Nobody can qualify the operator record linked to their own user.
    /// </summary>
    Task<QualificationDto> GrantAsync(GrantQualificationRequest request, CancellationToken cancellationToken = default);

    Task<QualificationDto> RevokeAsync(
        Guid qualificationId,
        RevokeQualificationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Operators (rows) by active skills (columns), optionally for one plant.</summary>
    Task<SkillMatrixDto> SkillMatrixAsync(Guid? plantId, CancellationToken cancellationToken = default);

    /// <summary>Good, scrap and rework quantities and labor minutes per operator from production reports.</summary>
    Task<LaborReportDto> LaborReportAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        Guid? plantId,
        CancellationToken cancellationToken = default);

    Task<QualificationCheckDto> CheckAsync(
        Guid operatorId,
        string skillCode,
        Guid? workCenterId,
        CancellationToken cancellationToken = default);
}

/// <summary>Skills, the skill matrix, operator qualifications (certifications, training, work center authorization) and labor reporting.</summary>
internal sealed class WorkforceService(
    IApplicationDbContext dbContext,
    IAccessGuard guard,
    IAuditTrail audit,
    ICurrentUser currentUser,
    IClock clock,
    QualificationChecker qualificationChecker) : IWorkforceService
{
    private const int DefaultLaborReportDays = 7;

    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    public async Task<IReadOnlyList<SkillDto>> SkillsAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Read, cancellationToken);
        var skills = dbContext.Skills.AsNoTracking();
        if (!includeInactive)
        {
            skills = skills.Where(skill => skill.IsActive);
        }
        var skillList = await skills.OrderBy(skill => skill.Code).ToListAsync(cancellationToken);
        return await SkillDtosAsync(skillList, cancellationToken);
    }

    public async Task<SkillDto> CreateSkillAsync(SkillRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Manage, cancellationToken);
        var skill = new Skill(
            request.Code,
            request.Name,
            request.Category,
            request.Description,
            request.RequiresCertificate,
            request.ValidityMonths);
        var codeExists = await dbContext.Skills.AnyAsync(existing => existing.Code == skill.Code, cancellationToken);
        if (codeExists)
        {
            throw new ConflictException($"Skill {skill.Code} already exists.");
        }
        dbContext.Skills.Add(skill);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await SkillDtosAsync([skill], cancellationToken))[0];
    }

    public async Task<SkillDto> UpdateSkillAsync(Guid skillId, SkillRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Manage, cancellationToken);
        var skill = await SkillAsync(skillId, cancellationToken);
        if (request.Version is { } expectedVersion)
        {
            dbContext.ExpectVersion(skill, expectedVersion);
        }
        skill.Update(request.Name, request.Category, request.Description, request.RequiresCertificate, request.ValidityMonths);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await SkillDtosAsync([skill], cancellationToken))[0];
    }

    public async Task<SkillDto> SetSkillActiveAsync(Guid skillId, bool active, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Manage, cancellationToken);
        var skill = await SkillAsync(skillId, cancellationToken);
        skill.SetActive(active);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(Skill),
            skill.Id.ToString(),
            active
                ? $"Skill {skill.Code} activated: operations that need it check operator qualifications"
                : $"Skill {skill.Code} deactivated: operations that need it no longer check qualifications");
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await SkillDtosAsync([skill], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<QualificationDto>> QualificationsAsync(
        QualificationFilter filter,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Read, cancellationToken);
        var qualifications = dbContext.OperatorQualifications.AsNoTracking();
        if (filter.OperatorId is { } operatorId)
        {
            qualifications = qualifications.Where(qualification => qualification.OperatorId == operatorId);
        }
        if (filter.SkillId is { } skillId)
        {
            qualifications = qualifications.Where(qualification => qualification.SkillId == skillId);
        }
        var today = Today;
        if (filter.ActiveOnly)
        {
            qualifications = qualifications.Where(qualification => qualification.Status == QualificationStatus.Active
                && (qualification.ValidUntil == null || qualification.ValidUntil >= today));
        }
        if (filter.ExpiringWithinDays is { } expiringWithinDays)
        {
            var horizon = today.AddDays(Math.Clamp(expiringWithinDays, 0, 3650));
            qualifications = qualifications.Where(qualification => qualification.Status == QualificationStatus.Active
                && qualification.ValidUntil != null
                && qualification.ValidUntil <= horizon);
        }
        var list = await qualifications
            .OrderBy(qualification => qualification.ValidUntil)
            .Take(2000)
            .ToListAsync(cancellationToken);
        return await QualificationDtosAsync(list, cancellationToken);
    }

    public async Task<QualificationDto> GrantAsync(GrantQualificationRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Manage, cancellationToken);
        var skill = await SkillAsync(request.SkillId, cancellationToken);
        var person = await dbContext.Operators
            .AsNoTracking()
            .Where(@operator => @operator.Id == request.OperatorId)
            .Select(@operator => new { @operator.Id, @operator.EmployeeNumber, @operator.IsActive, @operator.UserId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ValidationFailedException("operatorId", "Operator not found.");
        if (!person.IsActive)
        {
            throw new ValidationFailedException("operatorId", $"Operator {person.EmployeeNumber} is inactive.");
        }
        if (person.UserId is not null && person.UserId == currentUser.UserId)
        {
            throw new ValidationFailedException("operatorId", "You cannot grant a qualification to yourself; another person must do it.");
        }
        if (request.WorkCenterId is { } workCenterId)
        {
            var workCenterExists = await dbContext.WorkCenters.AnyAsync(workCenter => workCenter.Id == workCenterId, cancellationToken);
            if (!workCenterExists)
            {
                throw new ValidationFailedException("workCenterId", "Work center not found.");
            }
        }
        var qualificationData = new QualificationData(
            request.Level,
            request.QualifiedOn ?? Today,
            request.ValidUntil,
            request.CertificateNumber,
            request.TrainingReference,
            request.WorkCenterId,
            request.Notes);
        if (qualificationData.QualifiedOn > Today)
        {
            throw new ValidationFailedException("qualifiedOn", "The qualification date cannot be in the future.");
        }
        var existing = await dbContext.OperatorQualifications
            .FirstOrDefaultAsync(qualification => qualification.OperatorId == request.OperatorId
                && qualification.SkillId == request.SkillId
                && qualification.WorkCenterId == request.WorkCenterId,
                cancellationToken);
        OperatorQualification qualificationRecord;
        string action;
        if (existing is null)
        {
            qualificationRecord = new OperatorQualification(person.Id, skill, qualificationData, clock.UtcNow, guard.ActorName);
            dbContext.OperatorQualifications.Add(qualificationRecord);
            action = "granted";
        }
        else
        {
            existing.Renew(skill, qualificationData, clock.UtcNow, guard.ActorName);
            qualificationRecord = existing;
            action = "renewed";
        }
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(OperatorQualification),
            qualificationRecord.Id.ToString(),
            $"Qualification {skill.Code} ({qualificationRecord.Level}) {action} for operator {person.EmployeeNumber}"
                + (qualificationRecord.ValidUntil is { } validUntil ? $", valid until {validUntil:yyyy-MM-dd}" : ""));
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await QualificationDtosAsync([qualificationRecord], cancellationToken))[0];
    }

    public async Task<QualificationDto> RevokeAsync(
        Guid qualificationId,
        RevokeQualificationRequest request,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Manage, cancellationToken);
        var qualificationRecord = await dbContext.OperatorQualifications
            .FirstOrDefaultAsync(qualification => qualification.Id == qualificationId, cancellationToken)
            ?? throw new NotFoundException("Qualification", qualificationId);
        qualificationRecord.Revoke(request.Reason ?? "", clock.UtcNow, guard.ActorName);
        audit.Record(
            AuditAction.BusinessEvent,
            nameof(OperatorQualification),
            qualificationRecord.Id.ToString(),
            $"Qualification revoked ({request.Reason})");
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await QualificationDtosAsync([qualificationRecord], cancellationToken))[0];
    }

    public async Task<SkillMatrixDto> SkillMatrixAsync(Guid? plantId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Read, cancellationToken);
        var skills = await dbContext.Skills
            .AsNoTracking()
            .Where(skill => skill.IsActive)
            .OrderBy(skill => skill.Category)
            .ThenBy(skill => skill.Code)
            .ToListAsync(cancellationToken);
        var operators = dbContext.Operators.AsNoTracking().Where(@operator => @operator.IsActive);
        if (plantId is { } plantIdValue)
        {
            operators = operators.Where(@operator => @operator.PlantId == null || @operator.PlantId == plantIdValue);
        }
        var operatorList = await operators
            .OrderBy(@operator => @operator.LastName)
            .ThenBy(@operator => @operator.FirstName)
            .Take(1000)
            .Select(@operator => new { @operator.Id, @operator.EmployeeNumber, @operator.FirstName, @operator.LastName })
            .ToListAsync(cancellationToken);
        var operatorIds = operatorList.Select(@operator => @operator.Id).ToList();
        var qualifications = await dbContext.OperatorQualifications
            .AsNoTracking()
            .Where(qualification => operatorIds.Contains(qualification.OperatorId))
            .ToListAsync(cancellationToken);
        var today = Today;
        var rows = new List<SkillMatrixRowDto>();
        foreach (var person in operatorList)
        {
            var cells = new List<SkillMatrixCellDto>();
            foreach (var skill in skills)
            {
                // Prefer the plant-wide qualification; otherwise the best work-center-limited one.
                var qualificationsOfCell = qualifications
                    .Where(qualification => qualification.OperatorId == person.Id && qualification.SkillId == skill.Id)
                    .OrderBy(qualification => qualification.WorkCenterId is null ? 0 : 1)
                    .ThenByDescending(qualification => qualification.Status == QualificationStatus.Active)
                    .ThenByDescending(qualification => qualification.Level)
                    .ToList();
                var bestQualification = qualificationsOfCell.FirstOrDefault();
                if (bestQualification is null)
                {
                    cells.Add(new SkillMatrixCellDto(skill.Id, null, false, false, false, null, false));
                    continue;
                }
                var isRevoked = bestQualification.Status == QualificationStatus.Revoked;
                var isExpired = bestQualification.IsExpired(today);
                cells.Add(new SkillMatrixCellDto(
                    skill.Id,
                    bestQualification.Level,
                    !isRevoked && !isExpired && bestQualification.Level >= QualificationLevel.Qualified,
                    isExpired,
                    isRevoked,
                    bestQualification.ValidUntil,
                    bestQualification.WorkCenterId is not null));
            }
            rows.Add(new SkillMatrixRowDto(person.Id, person.EmployeeNumber, person.FirstName + " " + person.LastName, cells));
        }
        return new SkillMatrixDto(await SkillDtosAsync(skills, cancellationToken), rows);
    }

    public async Task<LaborReportDto> LaborReportAsync(
        DateTimeOffset? fromUtc,
        DateTimeOffset? toUtc,
        Guid? plantId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Read, cancellationToken);
        var periodEndUtc = toUtc ?? clock.UtcNow;
        var periodStartUtc = fromUtc ?? periodEndUtc.AddDays(-DefaultLaborReportDays);
        if (periodEndUtc <= periodStartUtc)
        {
            throw new ValidationFailedException("fromUtc", "The period must end after it starts.");
        }
        var orders = dbContext.ProductionOrders.AsNoTracking();
        if (plantId is { } plantIdValue)
        {
            orders = orders.Where(order => order.PlantId == plantIdValue);
        }
        // Reversals are stored as reports with negative quantities, so summing every report nets them out.
        var reports = await orders
            .SelectMany(order => order.Confirmations
                .Where(confirmation => confirmation.ConfirmedAtUtc >= periodStartUtc && confirmation.ConfirmedAtUtc < periodEndUtc)
                .Select(confirmation => new
                {
                    OrderId = order.Id,
                    confirmation.OperatorId,
                    confirmation.GoodQuantity,
                    confirmation.ScrapQuantity,
                    confirmation.ReworkQuantity,
                    confirmation.LaborMinutes,
                    IsReversal = confirmation.ReversalOfId != null
                }))
            .ToListAsync(cancellationToken);
        var operatorIds = reports
            .Where(report => report.OperatorId is not null)
            .Select(report => report.OperatorId!.Value)
            .Distinct()
            .ToList();
        var operatorLabels = await dbContext.Operators
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(@operator => operatorIds.Contains(@operator.Id))
            .ToDictionaryAsync(
                @operator => @operator.Id,
                @operator => (@operator.EmployeeNumber, @operator.FirstName + " " + @operator.LastName),
                cancellationToken);
        var rows = new List<LaborReportRowDto>();
        foreach (var reportsOfOperator in reports.GroupBy(report => report.OperatorId))
        {
            var employeeNumber = "-";
            var operatorName = "(no operator recorded)";
            if (reportsOfOperator.Key is { } operatorId && operatorLabels.TryGetValue(operatorId, out var label))
            {
                employeeNumber = label.Item1;
                operatorName = label.Item2;
            }
            rows.Add(new LaborReportRowDto(
                reportsOfOperator.Key,
                employeeNumber,
                operatorName,
                reportsOfOperator.Count(report => !report.IsReversal),
                reportsOfOperator.Sum(report => report.GoodQuantity),
                reportsOfOperator.Sum(report => report.ScrapQuantity),
                reportsOfOperator.Sum(report => report.ReworkQuantity),
                reportsOfOperator.Sum(report => report.LaborMinutes ?? 0),
                reportsOfOperator.Select(report => report.OrderId).Distinct().Count()));
        }
        var sortedRows = rows.OrderByDescending(row => row.LaborMinutes).ThenBy(row => row.EmployeeNumber, StringComparer.Ordinal).ToList();
        return new LaborReportDto(periodStartUtc, periodEndUtc, sortedRows);
    }

    public async Task<QualificationCheckDto> CheckAsync(
        Guid operatorId,
        string skillCode,
        Guid? workCenterId,
        CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Workforce.Read, cancellationToken);
        var normalizedSkillCode = (skillCode ?? "").Trim().ToUpperInvariant();
        var problem = await qualificationChecker.ProblemAsync(normalizedSkillCode, operatorId, workCenterId, cancellationToken);
        var isSkillControlled = await qualificationChecker.IsControlledAsync(normalizedSkillCode, cancellationToken);
        return new QualificationCheckDto(
            operatorId,
            normalizedSkillCode,
            isSkillControlled,
            problem is null,
            problem ?? (isSkillControlled ? "The operator is qualified." : $"Skill {normalizedSkillCode} is not controlled (not defined or inactive)."));
    }

    private async Task<Skill> SkillAsync(Guid skillId, CancellationToken cancellationToken)
    {
        return await dbContext.Skills.FirstOrDefaultAsync(skill => skill.Id == skillId, cancellationToken)
            ?? throw new NotFoundException("Skill", skillId);
    }

    private async Task<IReadOnlyList<SkillDto>> SkillDtosAsync(IReadOnlyList<Skill> skills, CancellationToken cancellationToken)
    {
        var skillIds = skills.Select(skill => skill.Id).ToList();
        var today = Today;
        var qualifiedCounts = await dbContext.OperatorQualifications
            .AsNoTracking()
            .Where(qualification => skillIds.Contains(qualification.SkillId)
                && qualification.Status == QualificationStatus.Active
                && qualification.Level >= QualificationLevel.Qualified
                && (qualification.ValidUntil == null || qualification.ValidUntil >= today))
            .GroupBy(qualification => qualification.SkillId)
            .Select(group => new { SkillId = group.Key, Count = group.Select(qualification => qualification.OperatorId).Distinct().Count() })
            .ToDictionaryAsync(row => row.SkillId, row => row.Count, cancellationToken);
        return skills
            .Select(skill => new SkillDto(
                skill.Id,
                skill.Code,
                skill.Name,
                skill.Category,
                skill.Description,
                skill.RequiresCertificate,
                skill.ValidityMonths,
                skill.IsActive,
                qualifiedCounts.GetValueOrDefault(skill.Id),
                skill.Version))
            .ToList();
    }

    private async Task<IReadOnlyList<QualificationDto>> QualificationDtosAsync(
        IReadOnlyList<OperatorQualification> qualifications,
        CancellationToken cancellationToken)
    {
        var operatorIds = qualifications.Select(qualification => qualification.OperatorId).Distinct().ToList();
        var skillIds = qualifications.Select(qualification => qualification.SkillId).Distinct().ToList();
        var workCenterIds = qualifications
            .Where(qualification => qualification.WorkCenterId is not null)
            .Select(qualification => qualification.WorkCenterId!.Value)
            .Distinct()
            .ToList();
        var operatorLabels = await dbContext.Operators
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(@operator => operatorIds.Contains(@operator.Id))
            .ToDictionaryAsync(
                @operator => @operator.Id,
                @operator => (@operator.EmployeeNumber, @operator.FirstName + " " + @operator.LastName),
                cancellationToken);
        var skillLabels = await dbContext.Skills
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(skill => skillIds.Contains(skill.Id))
            .ToDictionaryAsync(skill => skill.Id, skill => (skill.Code, skill.Name), cancellationToken);
        var workCenterCodes = await dbContext.WorkCenters
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(workCenter => workCenterIds.Contains(workCenter.Id))
            .ToDictionaryAsync(workCenter => workCenter.Id, workCenter => workCenter.Code, cancellationToken);
        var today = Today;
        var rows = new List<QualificationDto>();
        foreach (var qualification in qualifications)
        {
            var operatorLabel = operatorLabels.GetValueOrDefault(qualification.OperatorId, ("?", "?"));
            var skillLabel = skillLabels.GetValueOrDefault(qualification.SkillId, ("?", "?"));
            int? daysUntilExpiry = null;
            if (qualification.ValidUntil is { } validUntil)
            {
                daysUntilExpiry = validUntil.DayNumber - today.DayNumber;
            }
            string? workCenterCode = null;
            if (qualification.WorkCenterId is { } workCenterId)
            {
                workCenterCode = workCenterCodes.GetValueOrDefault(workCenterId);
            }
            rows.Add(new QualificationDto(
                qualification.Id,
                qualification.OperatorId,
                operatorLabel.Item1,
                operatorLabel.Item2,
                qualification.SkillId,
                skillLabel.Item1,
                skillLabel.Item2,
                qualification.Level,
                qualification.Status,
                qualification.QualifiedOn,
                qualification.ValidUntil,
                qualification.IsExpired(today),
                daysUntilExpiry,
                qualification.CertificateNumber,
                qualification.TrainingReference,
                qualification.WorkCenterId,
                workCenterCode,
                qualification.Notes,
                qualification.GrantedBy,
                qualification.GrantedAtUtc,
                qualification.RevokedBy,
                qualification.RevokedAtUtc,
                qualification.RevokeReason));
        }
        return rows;
    }
}
