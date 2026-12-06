namespace ECommerce.Application.Common.Exceptions;

/// <summary>The operation conflicts with the current state of the data (HTTP 409).</summary>
public sealed class ConflictException(string messageKey, params (string Name, object? Value)[] arguments)
    : AppException(messageKey, arguments);
