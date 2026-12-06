namespace ECommerce.Domain.Catalog;

/// <summary>
/// One unique visitor of a product. Its only purpose is to stop the same visitor from increasing
/// <see cref="Product.ViewCount"/> twice: (ProductId, VisitorHash) is the primary key.
/// The visitor's IP address itself is never stored — only a keyed hash of it.
/// </summary>
public sealed class ProductView
{
    /// <summary>HMAC-SHA256 output length.</summary>
    public const int VisitorHashLength = 32;

    private ProductView()
    {
    }

    public Guid ProductId { get; private set; }
    public byte[] VisitorHash { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
}
