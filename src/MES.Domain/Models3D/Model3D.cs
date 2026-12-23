using MES.Domain.Common;

namespace MES.Domain.Models3D;

/// <summary>
/// A 3D model that people can look at in the portal: rotate, zoom, explode into parts and follow annotated steps.
/// This row holds the description and the facts about the file; the bytes themselves are in
/// <see cref="Model3DContent"/> so that lists never load them.
/// </summary>
public class Model3D : TenantEntity
{
    private readonly List<Model3DLink> _links = [];
    private readonly List<Model3DAnnotation> _annotations = [];

    private Model3D() { }

    public Model3D(
        string code,
        string name,
        string? description,
        string revision,
        string fileName,
        long sizeBytes,
        string contentSha256,
        IEnumerable<string> partNames)
    {
        Code = Guard.Code(code);
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Revision = Guard.Required(revision, "Revision", 20);
        FileName = Guard.Required(fileName, "File name", 260);
        Format = Model3DFormat.Glb;
        SizeBytes = sizeBytes;
        ContentSha256 = contentSha256;
        PartNames = string.Join('\n', partNames);
        IsActive = true;
    }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }

    /// <summary>Revision of the model, for example the engineering change level of the CAD design.</summary>
    public string Revision { get; private set; } = default!;

    public string FileName { get; private set; } = default!;
    public Model3DFormat Format { get; private set; }
    public long SizeBytes { get; private set; }

    /// <summary>SHA-256 of the file, in lower-case hexadecimal. Also used as the cache tag of the download.</summary>
    public string ContentSha256 { get; private set; } = default!;

    /// <summary>Names of the parts (named nodes) found in the file, one per line.</summary>
    public string PartNames { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<Model3DLink> Links => _links;
    public IReadOnlyCollection<Model3DAnnotation> Annotations => _annotations;

    public IReadOnlyList<string> PartNameList => PartNames.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public void UpdateDetails(string name, string? description, string revision)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description");
        Revision = Guard.Required(revision, "Revision", 20);
    }

    /// <summary>Records that the file was replaced by a new one. Annotations stay; the user must check them.</summary>
    public void ReplaceFile(string fileName, long sizeBytes, string contentSha256, IEnumerable<string> partNames, string revision)
    {
        FileName = Guard.Required(fileName, "File name", 260);
        SizeBytes = sizeBytes;
        ContentSha256 = contentSha256;
        PartNames = string.Join('\n', partNames);
        Revision = Guard.Required(revision, "Revision", 20);
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }

    public Model3DLink Link(Model3DTargetKind targetKind, string targetCode)
    {
        var link = new Model3DLink(Id, targetKind, targetCode);
        if (_links.Any(existing => existing.TargetKind == link.TargetKind && existing.TargetCode == link.TargetCode))
        {
            throw new DomainException($"The model is already linked to {link.TargetKind} {link.TargetCode}.");
        }
        _links.Add(link);
        return link;
    }

    public void Unlink(Guid linkId)
    {
        var link = _links.FirstOrDefault(existing => existing.Id == linkId)
            ?? throw new DomainException("The link does not exist on this model.");
        _links.Remove(link);
    }

    public Model3DAnnotation AddAnnotation(
        int stepNumber,
        string title,
        string? instruction,
        string? anchorPosition,
        string? highlightPart,
        string? cameraPosition,
        string? cameraTarget)
    {
        var annotation = new Model3DAnnotation(
            Id, stepNumber, title, instruction, anchorPosition, highlightPart, cameraPosition, cameraTarget);
        ValidateHighlight(annotation.HighlightPart);
        _annotations.Add(annotation);
        return annotation;
    }

    public Model3DAnnotation UpdateAnnotation(
        Guid annotationId,
        int stepNumber,
        string title,
        string? instruction,
        string? anchorPosition,
        string? highlightPart,
        string? cameraPosition,
        string? cameraTarget)
    {
        var annotation = _annotations.FirstOrDefault(existing => existing.Id == annotationId)
            ?? throw new DomainException("The annotation does not exist on this model.");
        annotation.Update(stepNumber, title, instruction, anchorPosition, highlightPart, cameraPosition, cameraTarget);
        ValidateHighlight(annotation.HighlightPart);
        return annotation;
    }

    public void RemoveAnnotation(Guid annotationId)
    {
        var annotation = _annotations.FirstOrDefault(existing => existing.Id == annotationId)
            ?? throw new DomainException("The annotation does not exist on this model.");
        _annotations.Remove(annotation);
    }

    private void ValidateHighlight(string? highlightPart)
    {
        if (highlightPart is null)
        {
            return;
        }
        var known = PartNameList.Any(partName => string.Equals(partName, highlightPart, StringComparison.Ordinal));
        if (!known)
        {
            throw new DomainException($"The model has no part named {highlightPart}.");
        }
    }
}

/// <summary>The bytes of a model file. Kept in a table of its own so that listing models never reads them.</summary>
public class Model3DContent : TenantEntity
{
    private Model3DContent() { }

    public Model3DContent(Guid model3DId, byte[] bytes)
    {
        Model3DId = model3DId;
        Bytes = bytes;
    }

    public Guid Model3DId { get; private set; }
    public byte[] Bytes { get; private set; } = [];

    public void Replace(byte[] bytes)
    {
        Bytes = bytes;
    }
}

/// <summary>Says that a model is shown with a product, routing, operation, machine or tool.</summary>
public class Model3DLink : Entity
{
    private Model3DLink() { }

    internal Model3DLink(Guid model3DId, Model3DTargetKind targetKind, string targetCode)
    {
        Model3DId = model3DId;
        TargetKind = targetKind;
        TargetCode = Guard.Code(targetCode, "Target code");
    }

    public Guid Model3DId { get; private set; }
    public Model3DTargetKind TargetKind { get; private set; }
    public string TargetCode { get; private set; } = default!;
}

/// <summary>
/// A note on a model: a marker at a point, a part to highlight and the camera view to use. Annotations with a step
/// number above zero form the step-by-step work instruction, played in step order.
/// </summary>
public class Model3DAnnotation : Entity
{
    private Model3DAnnotation() { }

    internal Model3DAnnotation(
        Guid model3DId,
        int stepNumber,
        string title,
        string? instruction,
        string? anchorPosition,
        string? highlightPart,
        string? cameraPosition,
        string? cameraTarget)
    {
        Model3DId = model3DId;
        Update(stepNumber, title, instruction, anchorPosition, highlightPart, cameraPosition, cameraTarget);
    }

    public Guid Model3DId { get; private set; }

    /// <summary>Zero for a general note; 1, 2, 3 and so on for the steps of a work instruction.</summary>
    public int StepNumber { get; private set; }

    public string Title { get; private set; } = default!;
    public string? Instruction { get; private set; }

    /// <summary>Where the marker sits, as "x,y,z" in model units.</summary>
    public string? AnchorPosition { get; private set; }

    /// <summary>Name of the part to colour while this note is shown.</summary>
    public string? HighlightPart { get; private set; }

    public string? CameraPosition { get; private set; }
    public string? CameraTarget { get; private set; }

    internal void Update(
        int stepNumber,
        string title,
        string? instruction,
        string? anchorPosition,
        string? highlightPart,
        string? cameraPosition,
        string? cameraTarget)
    {
        if (stepNumber < 0 || stepNumber > 999)
        {
            throw new DomainException("Step number must be between 0 and 999.");
        }
        StepNumber = stepNumber;
        Title = Guard.Required(title, "Title", 200);
        Instruction = Guard.Optional(instruction, "Instruction", 2000);
        AnchorPosition = Vector3Text.Normalize(anchorPosition, "Marker position");
        HighlightPart = Guard.Optional(highlightPart, "Highlighted part", 200);
        CameraPosition = Vector3Text.Normalize(cameraPosition, "Camera position");
        CameraTarget = Vector3Text.Normalize(cameraTarget, "Camera target");
    }
}
