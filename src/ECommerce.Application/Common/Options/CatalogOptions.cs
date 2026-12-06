namespace ECommerce.Application.Common.Options;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    /// <summary>ISO 4217 currency code used for all prices (single currency in the MVP).</summary>
    public string Currency { get; set; } = "AZN";

    /// <summary>A product with this many items or fewer in stock counts as "low stock".</summary>
    public int LowStockThreshold { get; set; } = 5;
}
