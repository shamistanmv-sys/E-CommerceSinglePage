namespace ECommerce.Application.Interfaces;

/// <summary>The language of the current request (implemented in the API layer from Accept-Language).</summary>
public interface ICurrentLanguage
{
    /// <summary>Supported language code of the request, e.g. "az" or "en".</summary>
    string Code { get; }

    /// <summary>The shop's default language (stored in the main columns).</summary>
    string DefaultCode { get; }
}
