namespace ECommerce.Domain.Common;

/// <summary>Thrown when a business rule (invariant) of the domain model is violated.</summary>
public sealed class DomainException(string message, string? propertyName = null) : Exception(message)
{
    public string? PropertyName { get; } = propertyName;
}
