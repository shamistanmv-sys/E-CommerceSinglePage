namespace ECommerce.Application.Common.Exceptions;

/// <summary>The requested resource does not exist (HTTP 404).</summary>
public sealed class NotFoundException(string messageKey, params (string Name, object? Value)[] arguments)
    : AppException(messageKey, arguments);
