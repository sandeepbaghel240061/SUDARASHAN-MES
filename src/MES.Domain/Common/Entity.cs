namespace MES.Domain.Common;

/// <summary>Base for all persisted entities. Keys are time-ordered GUIDs generated in the domain.</summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}

/// <summary>Who/when stamps, maintained by the persistence layer.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTimeOffset? ModifiedAtUtc { get; set; }
    string? ModifiedBy { get; set; }
}

/// <summary>Rows are never physically deleted; they are flagged and filtered out.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTimeOffset? DeletedAtUtc { get; set; }
    string? DeletedBy { get; set; }
}

/// <summary>Row belongs to exactly one tenant and is filtered by the current tenant.</summary>
public interface ITenantScoped
{
    Guid TenantId { get; set; }
}

/// <summary>Optimistic concurrency token that works the same on PostgreSQL and SQL Server.</summary>
public interface IVersioned
{
    Guid Version { get; set; }
}

public abstract class AuditableEntity : Entity, IAuditable, ISoftDeletable, IVersioned
{
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

public abstract class TenantEntity : AuditableEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
}
