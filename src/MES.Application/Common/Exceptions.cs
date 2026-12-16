namespace MES.Application.Common;

/// <summary>Base for expected application errors; mapped to RFC 7807 problem responses.</summary>
public abstract class ApplicationErrorException(string message) : Exception(message);

public sealed class NotFoundException(string entity, object key)
    : ApplicationErrorException($"{entity} '{key}' was not found.");

/// <summary>Duplicate key, stale version or a state that blocks the request.</summary>
public sealed class ConflictException(string message) : ApplicationErrorException(message);

public sealed class ForbiddenException(string permission)
    : ApplicationErrorException($"You do not have the '{permission}' permission.")
{
    public string Permission { get; } = permission;
}

public sealed class UnauthenticatedException() : ApplicationErrorException("You must be signed in.");

public sealed class ValidationFailedException(IReadOnlyDictionary<string, string[]> errors)
    : ApplicationErrorException("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public ValidationFailedException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }
}
