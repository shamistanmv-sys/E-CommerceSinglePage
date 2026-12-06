namespace ECommerce.Application.Dtos.Products;

/// <summary>Product texts in an additional (non-default) language.</summary>
public sealed record ProductTranslationDto(string Language, string Name, string? ShortDescription, string? Description);
