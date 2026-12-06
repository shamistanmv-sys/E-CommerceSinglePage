namespace ECommerce.Application.Common.Exceptions;

/// <summary>Uploaded file is rejected because of its type, content or size (HTTP 415 / 413).</summary>
public sealed class InvalidFileException(
    string messageKey,
    bool tooLarge,
    params (string Name, object? Value)[] arguments) : AppException(messageKey, arguments)
{
    public bool TooLarge { get; } = tooLarge;
}
