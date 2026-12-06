namespace ECommerce.Application.Models.Catalog;

/// <summary>Category texts in one additional language.</summary>
public sealed record CategoryNodeTranslation(string Language, string Name, string? Description);
