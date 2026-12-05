namespace ECommerce.Application.Common;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    /// <summary>ISO 4217 currency code used for all prices (single currency in the MVP).</summary>
    public string Currency { get; set; } = "AZN";
}
