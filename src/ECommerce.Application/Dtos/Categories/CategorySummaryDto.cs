namespace ECommerce.Application.Dtos.Categories;

public sealed record CategorySummaryDto(Guid Id, string Name, string Slug, string? ImageUrl, int ProductCount);
