using MES.Domain.Common;
using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Abstractions;

/// <summary>Creates the starter catalog. Shared by the catalog service and the demo data.</summary>
public static class ReasonCodeSeeding
{
    /// <summary>Adds the starter codes that do not exist yet to the unit of work (does not save). Returns how many were added.</summary>
    public static async Task<int> AddMissingDefaultsAsync(IApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        var existingCodes = await db.ReasonCodes
            .Select(reasonCode => new { reasonCode.Id, reasonCode.Code })
            .ToDictionaryAsync(reasonCode => reasonCode.Code, reasonCode => reasonCode.Id, cancellationToken);
        var created = 0;
        foreach (var specification in ReasonCodeDefaults.Specifications)
        {
            var code = Guard.Code(specification.Code);
            if (existingCodes.ContainsKey(code))
            {
                continue;
            }
            Guid? parentId = specification.ParentCode is { } parentCode && existingCodes.TryGetValue(parentCode, out var foundParentId)
                ? foundParentId
                : null;
            var reasonCode = new ReasonCode(
                code,
                specification.Name,
                specification.Category,
                specification.Contexts,
                parentId);
            reasonCode.Update(
                specification.Name,
                specification.Category,
                specification.Contexts,
                null,
                specification.Severity,
                specification.RequiresComment,
                parentId);
            reasonCode.SetQualityRule(specification.QualityAction, null, specification.QualityMinimumQuantity);
            db.ReasonCodes.Add(reasonCode);
            existingCodes[code] = reasonCode.Id;
            created++;
        }
        return created;
    }
}
