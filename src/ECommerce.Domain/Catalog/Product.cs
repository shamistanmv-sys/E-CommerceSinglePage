using ECommerce.Domain.Common;

namespace ECommerce.Domain.Catalog;

public sealed class Product : AuditableEntity
{
    public const int NameMaxLength = 200;
    public const int SlugMaxLength = 220;
    public const int SkuMaxLength = 64;
    public const int ShortDescriptionMaxLength = 500;
    public const int DescriptionMaxLength = 10000;
    public const int MaxImages = 10;

    private readonly List<ProductImage> _images = [];
    private readonly List<ProductTranslation> _translations = [];

    private Product()
    {
    }

    public Product(string name, string slug, string sku, Guid categoryId)
    {
        SetBasicInfo(name, slug, sku, null, null);
        CategoryId = categoryId;
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public string? ShortDescription { get; private set; }
    public string? Description { get; private set; }

    public decimal Price { get; private set; }
    public decimal? DiscountPrice { get; private set; }
    public int StockQuantity { get; private set; }

    public bool IsActive { get; private set; }
    public bool IsFeatured { get; private set; }

    /// <summary>
    /// Number of unique visitors (by IP) who opened the product. Kept on the product row so lists read it
    /// without counting; increased in batches by the view tracker, never by the entity itself.
    /// </summary>
    public int ViewCount { get; private set; }

    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }

    public IReadOnlyCollection<ProductImage> Images => _images;

    /// <summary>Texts in additional languages (the default language lives in Name / ShortDescription / Description).</summary>
    public IReadOnlyCollection<ProductTranslation> Translations => _translations;

    /// <summary>
    /// The price the customer actually pays (DiscountPrice ?? Price). Stored, so price filters and
    /// price sorting can use an index instead of computing COALESCE for every row.
    /// </summary>
    public decimal EffectivePrice { get; private set; }

    public void SetBasicInfo(string name, string slug, string sku, string? shortDescription, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.", nameof(Name));
        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("Product slug is required.", nameof(Slug));
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU is required.", nameof(Sku));

        Name = name.Trim();
        Slug = slug;
        Sku = sku.Trim().ToUpperInvariant();
        ShortDescription = string.IsNullOrWhiteSpace(shortDescription) ? null : shortDescription.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void SetPricing(decimal price, decimal? discountPrice)
    {
        if (price < 0)
            throw new DomainException("Price cannot be negative.", nameof(Price));
        if (discountPrice.HasValue && (discountPrice.Value <= 0 || discountPrice.Value >= price))
            throw new DomainException("Discount price must be greater than 0 and less than the price.", nameof(DiscountPrice));

        Price = decimal.Round(price, 2);
        DiscountPrice = discountPrice.HasValue ? decimal.Round(discountPrice.Value, 2) : null;
        EffectivePrice = DiscountPrice ?? Price;
    }

    public void SetStock(int quantity)
    {
        if (quantity < 0)
            throw new DomainException("Stock quantity cannot be negative.", nameof(StockQuantity));

        StockQuantity = quantity;
    }

    public void SetStatus(bool isActive, bool isFeatured)
    {
        IsActive = isActive;
        IsFeatured = isFeatured;
    }

    public void MoveToCategory(Guid categoryId) => CategoryId = categoryId;

    /// <summary>Replaces the set of translations: existing languages are updated, missing ones removed, new ones added.</summary>
    public void SetTranslations(IEnumerable<(string Language, string Name, string? ShortDescription, string? Description)> translations)
    {
        var items = translations.ToList();
        if (items.Any(t => string.IsNullOrWhiteSpace(t.Language) || string.IsNullOrWhiteSpace(t.Name)))
            throw new DomainException("Translation language and name are required.", nameof(Translations));
        if (items.Select(t => t.Language).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Count)
            throw new DomainException("A language can be translated only once.", nameof(Translations));

        _translations.RemoveAll(existing => items.All(t => !t.Language.Equals(existing.Language, StringComparison.OrdinalIgnoreCase)));

        foreach (var (language, name, shortDescription, description) in items)
        {
            var existing = _translations.FirstOrDefault(t => t.Language.Equals(language, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
                _translations.Add(new ProductTranslation(language.ToLowerInvariant(), name, shortDescription, description));
            else
                existing.Update(name, shortDescription, description);
        }
    }

    public ProductImage AddImage(string storageKey, string? altText)
    {
        if (_images.Count >= MaxImages)
            throw new DomainException($"A product can have at most {MaxImages} images.", "Images");

        var image = new ProductImage(Id, storageKey, altText, sortOrder: _images.Count == 0 ? 0 : _images.Max(i => i.SortOrder) + 1);
        if (_images.Count == 0)
            image.MarkAsMain(true);

        _images.Add(image);
        return image;
    }

    public void SetMainImage(Guid imageId)
    {
        if (_images.All(i => i.Id != imageId))
            throw new DomainException("Image does not belong to this product.", "Images");

        foreach (var image in _images)
            image.MarkAsMain(image.Id == imageId);
    }

    public ProductImage RemoveImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(i => i.Id == imageId)
                    ?? throw new DomainException("Image does not belong to this product.", "Images");

        _images.Remove(image);

        // Keep exactly one main image when images remain.
        if (image.IsMain && _images.Count > 0)
            _images.OrderBy(i => i.SortOrder).First().MarkAsMain(true);

        return image;
    }
}
