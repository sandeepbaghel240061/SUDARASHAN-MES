using MES.Domain.Quality;

namespace MES.ModelDefects;

/// <summary>
/// The list of reasons a defect can be given. This is a thin seam: the shared reason-code catalog of the quality
/// module is expected to replace <see cref="StandardDefectReasonCatalog"/>. To switch, register another
/// implementation of this interface in <c>AddMesModelDefects</c>; nothing else changes.
/// </summary>
public interface IDefectReasonCatalog
{
    Task<IReadOnlyList<DefectChoiceDto>> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Interim reasons: the six classic cause groups (man, machine, material, method, measurement, environment).
/// Used until the shared reason-code catalog exists.
/// </summary>
internal sealed class StandardDefectReasonCatalog : IDefectReasonCatalog
{
    private static readonly IReadOnlyList<DefectChoiceDto> Reasons =
    [
        new(null, "MAN", "Operator / handling", "Cause group", null),
        new(null, "MACHINE", "Machine or tool", "Cause group", null),
        new(null, "MATERIAL", "Material or supplier", "Cause group", null),
        new(null, "METHOD", "Method or work instruction", "Cause group", null),
        new(null, "MEASUREMENT", "Measurement or gauge", "Cause group", null),
        new(null, "ENVIRONMENT", "Environment", "Cause group", null),
    ];

    public Task<IReadOnlyList<DefectChoiceDto>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Reasons);
}
