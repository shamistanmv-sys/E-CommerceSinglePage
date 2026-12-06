namespace ECommerce.Api.Resources;

/// <summary>
/// Marker type for <c>IStringLocalizer&lt;SharedResource&gt;</c>. All user-facing API texts live in
/// <c>SharedResource.resx</c> (Azerbaijani, default) and <c>SharedResource.&lt;culture&gt;.resx</c> (other languages).
/// Adding a language = copy the .resx, translate the values, add the culture to "Localization:SupportedCultures".
/// </summary>
public sealed class SharedResource;
