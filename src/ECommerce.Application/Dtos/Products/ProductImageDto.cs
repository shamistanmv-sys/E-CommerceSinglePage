namespace ECommerce.Application.Dtos.Products;

public sealed record ProductImageDto(Guid Id, string Url, string? AltText, bool IsMain, int SortOrder);
