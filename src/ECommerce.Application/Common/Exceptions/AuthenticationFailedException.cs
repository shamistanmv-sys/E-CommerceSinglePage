namespace ECommerce.Application.Common.Exceptions;

/// <summary>Credentials or token are not valid (HTTP 401).</summary>
public sealed class AuthenticationFailedException(string messageKey, params (string Name, object? Value)[] arguments)
    : AppException(messageKey, arguments);
