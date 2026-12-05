namespace ECommerce.Application.Catalog.Categories;

public sealed record BreadcrumbDto(string Name, string Slug);

public sealed record CategorySummaryDto(Guid Id, string Name, string Slug, string? ImageUrl, int ProductCount);

/// <summary>Public category tree node (active categories only).</summary>
public sealed record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int ProductCount,
    IReadOnlyList<CategoryTreeDto> Children);

public sealed record CategoryDetailsDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int ProductCount,
    IReadOnlyList<BreadcrumbDto> Breadcrumbs,
    IReadOnlyList<CategorySummaryDto> Children);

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

public sealed record AdminCategoryDto(
    Guid Id,
    Guid? ParentId,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int SortOrder,
    bool IsActive,
    int ProductCount,
    int ChildCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpsertCategoryRequest(
    string Name,
    string? Slug,
    string? Description,
    Guid? ParentId,
    int? SortOrder,
    bool IsActive = true);

public sealed record SortOrderItem(Guid Id, int SortOrder);
