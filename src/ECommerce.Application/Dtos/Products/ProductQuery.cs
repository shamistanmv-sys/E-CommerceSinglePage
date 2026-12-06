namespace ECommerce.Application.Dtos.Products;

/// <summary>Public product list filters (query string).</summary>
public sealed record ProductQuery
{
    /// <summary>Category slug; products of all active subcategories are included.</summary>
    public string? Category { get; init; }

    /// <summary>Free text search on name and SKU.</summary>
    public string? Q { get; init; }

    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool? InStock { get; init; }
    public bool? OnSale { get; init; }
    public string? Sort { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}
