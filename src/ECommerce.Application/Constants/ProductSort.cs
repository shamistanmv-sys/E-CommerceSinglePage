namespace ECommerce.Application.Constants;

/// <summary>Sort keys accepted by product listings (part of the public API contract, not UI text).</summary>
public static class ProductSort
{
    public const string Newest = "newest";
    public const string PriceAsc = "price_asc";
    public const string PriceDesc = "price_desc";
    public const string NameAsc = "name_asc";
    public const string NameDesc = "name_desc";

    public static readonly IReadOnlyCollection<string> All = [Newest, PriceAsc, PriceDesc, NameAsc, NameDesc];
}
