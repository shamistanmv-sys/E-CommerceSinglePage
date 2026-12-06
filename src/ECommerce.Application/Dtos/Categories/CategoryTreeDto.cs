namespace ECommerce.Application.Dtos.Categories;

/// <summary>Public category tree node (active categories only).</summary>
public sealed record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int ProductCount,
    IReadOnlyList<CategoryTreeDto> Children);
