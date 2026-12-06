namespace ECommerce.Application.Dtos.Categories;

/// <summary>Admin tree node (includes inactive categories and management fields).</summary>
public sealed record AdminCategoryTreeDto(
    Guid Id,
    Guid? ParentId,
    string Name,
    string Slug,
    string? ImageUrl,
    int SortOrder,
    bool IsActive,
    int ProductCount,
    IReadOnlyList<AdminCategoryTreeDto> Children);
