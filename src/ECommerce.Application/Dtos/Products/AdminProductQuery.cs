namespace ECommerce.Application.Dtos.Products;

/// <summary>Admin product list filters (query string).</summary>
public sealed record AdminProductQuery
{
    public string? Q { get; init; }
    public Guid? CategoryId { get; init; }
    public bool? IsActive { get; init; }
    public bool? IsFeatured { get; init; }
    public bool? LowStock { get; init; }
    public string? Sort { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}
