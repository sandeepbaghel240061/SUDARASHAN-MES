namespace MES.Domain.Common;

/// <summary>Raised when a business rule is violated. Mapped to HTTP 422 / UI validation message.</summary>
public class DomainException(string message) : Exception(message);
