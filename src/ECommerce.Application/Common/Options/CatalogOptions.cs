namespace ECommerce.Application.Common.Options;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    /// <summary>ISO 4217 currency code used for all prices (single currency in the MVP).</summary>
    public string Currency { get; set; } = "AZN";

    /// <summary>A product with this many items or fewer in stock counts as "low stock".</summary>
    public int LowStockThreshold { get; set; } = 5;

    /// <summary>
    /// Public search counts its results only up to this number; more is reported as "N+".
    /// A broad word ("drel") can match a large part of a big catalog, and an exact count of all
    /// matches would be the slowest part of the request.
    /// </summary>
    public int SearchCountLimit { get; set; } = 1000;
}
