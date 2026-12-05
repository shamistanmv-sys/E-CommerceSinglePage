namespace ECommerce.Application.Common.Exceptions;

/// <summary>Base type for expected application errors that map to 4xx HTTP responses.</summary>
public abstract class AppException(string message) : Exception(message);

public sealed class NotFoundException(string message) : AppException(message)
{
    public static NotFoundException For(string entityName, object key) =>
        new($"{entityName} tapılmadı ({key}).");
}

public sealed class ConflictException(string message) : AppException(message);

public sealed class AuthenticationFailedException(string message) : AppException(message);

/// <summary>Validation error that is detected outside FluentValidation validators (e.g. after a DB lookup).</summary>
public sealed class RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("Bir və ya bir neçə sahə yanlışdır.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public RequestValidationException(string propertyName, string error)
        : this(new Dictionary<string, string[]> { [propertyName] = [error] })
    {
    }
}

/// <summary>Uploaded file is rejected (type or size).</summary>
public sealed class InvalidFileException(string message, bool tooLarge = false) : AppException(message)
{
    public bool TooLarge { get; } = tooLarge;
}
