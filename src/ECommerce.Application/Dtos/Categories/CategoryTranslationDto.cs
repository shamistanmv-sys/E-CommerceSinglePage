namespace ECommerce.Application.Dtos.Categories;

/// <summary>Category texts in an additional (non-default) language.</summary>
public sealed record CategoryTranslationDto(string Language, string Name, string? Description);
