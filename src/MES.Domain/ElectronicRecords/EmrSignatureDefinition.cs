using MES.Domain.Common;

namespace MES.Domain.ElectronicRecords;

/// <summary>
/// The signatures an electronic record needs: which role signs, what kind of signature it is, in which order,
/// and whether it must be given before production continues (inline) or may follow (delayed).
/// </summary>
public class EmrSignatureDefinition : TenantEntity
{
    private readonly List<EmrSignatureStepDefinition> _steps = [];

    private EmrSignatureDefinition() { }

    public EmrSignatureDefinition(string code, string? description, bool enforceSequence)
    {
        Code = Guard.Code(code);
        Description = Guard.Optional(description, "Description", 500);
        EnforceSequence = enforceSequence;
    }

    public string Code { get; private set; } = default!;
    public string? Description { get; private set; }

    /// <summary>When set, the steps must be signed in the order of their sequence numbers.</summary>
    public bool EnforceSequence { get; private set; }

    public IReadOnlyCollection<EmrSignatureStepDefinition> Steps => _steps;

    public void Update(string? description, bool enforceSequence)
    {
        Description = Guard.Optional(description, "Description", 500);
        EnforceSequence = enforceSequence;
    }

    public EmrSignatureStepDefinition AddStep(
        string code,
        string signatureClass,
        string roleName,
        int sequenceNumber,
        EmrSignatureTimeline timeline,
        bool isBlocking,
        string? description)
    {
        var step = new EmrSignatureStepDefinition(Id, code, signatureClass, roleName, sequenceNumber, timeline, isBlocking, description);
        if (_steps.Any(existing => existing.Code == step.Code))
        {
            throw new DomainException($"Signature step {step.Code} already exists.");
        }
        _steps.Add(step);
        return step;
    }

    public void RemoveStep(Guid stepId)
    {
        var step = _steps.FirstOrDefault(existing => existing.Id == stepId)
            ?? throw new DomainException("Signature step not found.");
        _steps.Remove(step);
    }
}

/// <summary>One required signature of a signature definition.</summary>
public class EmrSignatureStepDefinition : Entity
{
    private EmrSignatureStepDefinition() { }

    internal EmrSignatureStepDefinition(
        Guid signatureDefinitionId,
        string code,
        string signatureClass,
        string roleName,
        int sequenceNumber,
        EmrSignatureTimeline timeline,
        bool isBlocking,
        string? description)
    {
        EmrSignatureDefinitionId = signatureDefinitionId;
        Code = Guard.Code(code, "Signature step code");
        SignatureClass = Guard.Required(signatureClass, "Signature class", 50);
        RoleName = Guard.Required(roleName, "Role", 100);
        if (sequenceNumber < 1)
        {
            throw new DomainException("The sequence number must be 1 or more.");
        }
        SequenceNumber = sequenceNumber;
        if (timeline == EmrSignatureTimeline.Inline && isBlocking)
        {
            throw new DomainException(
                "An inline signature already stops production until it is signed; the blocking option is for delayed signatures.");
        }
        Timeline = timeline;
        IsBlocking = isBlocking;
        Description = Guard.Optional(description, "Description", 500);
    }

    public Guid EmrSignatureDefinitionId { get; private set; }
    public string Code { get; private set; } = default!;

    /// <summary>The meaning of the signature, such as Approval, Verification or Review.</summary>
    public string SignatureClass { get; private set; } = default!;

    /// <summary>Name of the role a user needs to give this signature.</summary>
    public string RoleName { get; private set; } = default!;

    public int SequenceNumber { get; private set; }
    public EmrSignatureTimeline Timeline { get; private set; }

    /// <summary>A delayed signature that must be signed before the report can be closed.</summary>
    public bool IsBlocking { get; private set; }

    public string? Description { get; private set; }
}
