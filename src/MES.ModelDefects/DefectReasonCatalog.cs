using MES.Application.Abstractions;
using MES.Domain.ReasonCodes;
using Microsoft.EntityFrameworkCore;

namespace MES.ModelDefects;

/// <summary>
/// The list of reasons a defect can be given. The default implementation offers the codes of the shared reason-code
/// catalog (module MES.ReasonCodes) that are allowed in the context <see cref="ReasonContext.ModelDefect"/>.
/// </summary>
public interface IDefectReasonCatalog
{
    Task<IReadOnlyList<DefectChoiceDto>> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>Active codes of the shared catalog that apply to defects recorded on 3D models, in hierarchy order.</summary>
internal sealed class SharedCatalogDefectReasonCatalog(IApplicationDbContext db) : IDefectReasonCatalog
{
    public async Task<IReadOnlyList<DefectChoiceDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var activeCodes = await db.ReasonCodes
            .AsNoTracking()
            .Where(reasonCode => reasonCode.IsActive)
            .OrderBy(reasonCode => reasonCode.Code)
            .ToListAsync(cancellationToken);
        return activeCodes
            .Where(reasonCode => reasonCode.AppliesTo(ReasonContext.ModelDefect))
            .Select(reasonCode => new DefectChoiceDto(reasonCode.Id, reasonCode.Code, reasonCode.Name, reasonCode.Category.ToString(), reasonCode.Severity))
            .ToList();
    }
}
