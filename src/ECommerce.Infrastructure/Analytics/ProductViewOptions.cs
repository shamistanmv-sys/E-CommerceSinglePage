namespace ECommerce.Infrastructure.Analytics;

/// <summary>Product view counter settings (configuration section "ProductViews").</summary>
public sealed class ProductViewOptions
{
    public const string SectionName = "ProductViews";

    /// <summary>
    /// Secret key of the IP hash (HMAC-SHA256). Empty = derived from Jwt:SigningKey.
    /// Changing it makes every visitor "new" again, so keep it stable.
    /// </summary>
    public string HashKey { get; set; } = string.Empty;

    /// <summary>Views waiting to be written. When full, new views are dropped instead of using more memory.</summary>
    public int QueueCapacity { get; set; } = 10_000;

    /// <summary>Maximum views written in one SQL statement.</summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>How often queued views are written to the database.</summary>
    public int FlushIntervalSeconds { get; set; } = 5;

    /// <summary>
    /// Visitors remembered in memory, so repeated page opens do not even reach the database.
    /// The database primary key remains the real uniqueness rule.
    /// </summary>
    public int RecentVisitorCacheSize { get; set; } = 100_000;
}
