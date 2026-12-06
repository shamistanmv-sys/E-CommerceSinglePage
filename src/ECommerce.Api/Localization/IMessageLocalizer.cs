namespace ECommerce.Api.Localization;

/// <summary>Turns translation keys coming from the application layer into texts in the request's language.</summary>
public interface IMessageLocalizer
{
    string this[string key] { get; }

    /// <param name="key">Resource key, e.g. <c>Product.SkuTaken</c>.</param>
    /// <param name="arguments">Values for named placeholders such as <c>{MaxLength}</c>.</param>
    /// <param name="fallback">Text to use when the key has no translation (defaults to the key itself).</param>
    string Get(string key, IReadOnlyDictionary<string, object?>? arguments = null, string? fallback = null);
}
