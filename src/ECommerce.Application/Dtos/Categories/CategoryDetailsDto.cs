namespace ECommerce.Application.Dtos.Categories;

public sealed record CategoryDetailsDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int ProductCount,
    IReadOnlyList<BreadcrumbDto> Breadcrumbs,
    IReadOnlyList<CategorySummaryDto> Children);
