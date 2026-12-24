using MES.Domain.Common;

namespace MES.Domain.Custom;

/// <summary>The kind of item a developer makes in the Process Builder.</summary>
public enum CustomKind
{
    /// <summary>A table with columns of the developer's choice; its rows are stored by the platform (no SQL needed).</summary>
    Table = 1,
    /// <summary>A reusable calculation: parameters and one expression, callable from custom operations and tests.</summary>
    Function = 2,
    /// <summary>A step type with its own settings, outcomes and a list of safe actions; used in a process as the step "custom operation".</summary>
    Operation = 3,
    /// <summary>A screen with fields that saves to a custom table or starts a process.</summary>
    Form = 4,
    /// <summary>A whole solution (for example assembly, quality, warehouse or reporting): it groups processes, rules, custom items, a portal menu, dashboards and settings, and is released as one.</summary>
    Project = 5,
}

public enum CustomStatus
{
    /// <summary>Never published: it cannot be used yet.</summary>
    Draft = 1,
    /// <summary>Published at least once: the published definition is the one that runs.</summary>
    Published = 2,
}

/// <summary>
/// A custom table, function, operation or form made by a developer without changing core code. The definition has
/// two copies: the draft (being edited) and the published one (the only one that runs). Publishing copies the draft
/// to the published definition and needs a second person (the last editor cannot publish). The definition body is
/// JSON whose layout depends on <see cref="Kind"/>; the application layer validates it.
/// </summary>
public class CustomDefinition : TenantEntity
{
    private CustomDefinition() { }

    public CustomDefinition(CustomKind kind, string code, string name, string? description, string bodyJson, string actor)
    {
        Kind = kind;
        Code = Guard.Code(code, "Code");
        Status = CustomStatus.Draft;
        IsActive = true;
        ChangeDraft(name, description, bodyJson, actor);
    }

    public CustomKind Kind { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public CustomStatus Status { get; private set; }
    /// <summary>A switched-off item cannot be used by new process designs and new rows.</summary>
    public bool IsActive { get; private set; }
    public string DraftJson { get; private set; } = default!;
    public string? PublishedJson { get; private set; }
    /// <summary>Raised on every change of the draft.</summary>
    public int DraftRevision { get; private set; }
    /// <summary>The draft revision that was published (0 when never published).</summary>
    public int PublishedRevision { get; private set; }
    public string LastEditedBy { get; private set; } = default!;
    public string? PublishedBy { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public bool HasUnpublishedChanges => PublishedRevision != DraftRevision;

    public void ChangeDraft(string name, string? description, string bodyJson, string actor)
    {
        Name = Guard.Required(name, "Name");
        Description = Guard.Optional(description, "Description", 2000);
        if (string.IsNullOrWhiteSpace(bodyJson))
        {
            throw new DomainException("The definition is empty.");
        }
        DraftJson = bodyJson;
        DraftRevision++;
        LastEditedBy = actor;
    }

    /// <summary>
    /// Makes the draft the published definition. The person who last changed the draft cannot publish it (four-eyes
    /// principle). The caller validates the draft first.
    /// </summary>
    public void Publish(string actor, DateTimeOffset now)
    {
        if (!HasUnpublishedChanges)
        {
            throw new DomainException($"{Kind} {Code} has no changes to publish.");
        }
        if (string.Equals(LastEditedBy, actor, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("The person who last changed a custom item cannot publish it; ask a second person.");
        }
        PublishedJson = DraftJson;
        PublishedRevision = DraftRevision;
        PublishedBy = actor;
        PublishedAtUtc = now;
        Status = CustomStatus.Published;
    }

    /// <summary>Throws away the unpublished changes and goes back to the published definition.</summary>
    public void DiscardDraft(string actor)
    {
        if (PublishedJson is null)
        {
            throw new DomainException($"{Kind} {Code} was never published; there is nothing to go back to.");
        }
        DraftJson = PublishedJson;
        DraftRevision++;
        // The draft now equals the published definition: record it as that revision.
        PublishedRevision = DraftRevision;
        LastEditedBy = actor;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }
}

/// <summary>One row of a custom table. The values are stored as JSON by column name and checked against the published table definition.</summary>
public class CustomTableRow : TenantEntity
{
    private CustomTableRow() { }

    public CustomTableRow(Guid customTableId, string dataJson)
    {
        CustomTableId = customTableId;
        DataJson = dataJson;
    }

    public Guid CustomTableId { get; private set; }
    public string DataJson { get; private set; } = default!;

    public void Change(string dataJson)
    {
        DataJson = dataJson;
    }
}

/// <summary>
/// Switches a released project on for the whole tenant (no plant) or for one plant. A project that is not enabled
/// shows no menu and no screens in the portal.
/// </summary>
public class CustomProjectEnablement : TenantEntity
{
    private CustomProjectEnablement() { }

    public CustomProjectEnablement(string projectCode, Guid? plantId, string actor)
    {
        ProjectCode = Guard.Code(projectCode, "Project code");
        PlantId = plantId;
        EnabledBy = actor;
    }

    public string ProjectCode { get; private set; } = default!;
    /// <summary>Null: enabled for the whole tenant.</summary>
    public Guid? PlantId { get; private set; }
    public string EnabledBy { get; private set; } = default!;
}
