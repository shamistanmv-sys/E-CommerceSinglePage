namespace ECommerce.Application.Common.Exceptions;

/// <summary>
/// Base type for expected application errors that map to 4xx HTTP responses.
/// It carries a translation key (not a user-facing text): the API layer turns
/// <see cref="MessageKey"/> + <see cref="Arguments"/> into a message in the caller's language.
/// </summary>
public abstract class AppException(string messageKey, params (string Name, object? Value)[] arguments)
    : Exception(messageKey)
{
    /// <summary>Resource key, e.g. <c>Product.SkuTaken</c>. Also used as <see cref="Exception.Message"/> for logs.</summary>
    public string MessageKey { get; } = messageKey;

    /// <summary>Values for the named placeholders of the translated text, e.g. <c>{MaxLength}</c>.</summary>
    public IReadOnlyDictionary<string, object?> Arguments { get; } =
        arguments.ToDictionary(a => a.Name, a => a.Value, StringComparer.Ordinal);
}
