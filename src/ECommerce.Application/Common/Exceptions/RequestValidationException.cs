namespace ECommerce.Application.Common.Exceptions;

/// <summary>
/// A field error that is detected outside FluentValidation validators (e.g. after a database lookup).
/// Returned as HTTP 400 in the same shape as validator errors.
/// </summary>
public sealed class RequestValidationException(
    string propertyName,
    string messageKey,
    params (string Name, object? Value)[] arguments) : AppException(messageKey, arguments)
{
    public string PropertyName { get; } = propertyName;
}
