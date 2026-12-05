using ECommerce.Domain.Common;

namespace ECommerce.Domain.Catalog;

/// <summary>
/// Product image metadata. Only the storage key (relative path / object key) is stored;
/// the file itself lives in file/object storage.
/// </summary>
public sealed class ProductImage : Entity
{
    public const int StorageKeyMaxLength = 400;
    public const int AltTextMaxLength = 250;

    private ProductImage()
    {
    }

    internal ProductImage(Guid productId, string storageKey, string? altText, int sortOrder)
    {
        ProductId = productId;
        StorageKey = storageKey;
        AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim();
        SortOrder = sortOrder;
    }

    public Guid ProductId { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string? AltText { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsMain { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }

    internal void MarkAsMain(bool isMain) => IsMain = isMain;

    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;
}
