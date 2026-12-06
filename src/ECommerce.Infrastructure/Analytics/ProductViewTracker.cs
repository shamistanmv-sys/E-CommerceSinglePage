using System.Net;
using System.Security.Cryptography;
using System.Text;
using ECommerce.Application.Interfaces;
using ECommerce.Infrastructure.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ECommerce.Infrastructure.Analytics;

/// <summary>
/// Hashes the visitor IP, skips visitors seen recently and queues the rest. No I/O on the request path.
/// </summary>
internal sealed class ProductViewTracker : IProductViewTracker, IDisposable
{
    private static readonly TimeSpan RecentVisitorTtl = TimeSpan.FromHours(6);

    private readonly ProductViewQueue _queue;
    private readonly byte[] _hashKey;
    private readonly MemoryCache _recentVisitors;

    public ProductViewTracker(ProductViewQueue queue, IOptions<ProductViewOptions> options, IOptions<JwtOptions> jwtOptions)
    {
        _queue = queue;
        var key = string.IsNullOrWhiteSpace(options.Value.HashKey) ? jwtOptions.Value.SigningKey : options.Value.HashKey;
        _hashKey = SHA256.HashData(Encoding.UTF8.GetBytes("product-views:" + key));
        // Own cache with a size limit, so many unique visitors cannot grow memory without bound.
        _recentVisitors = new MemoryCache(new MemoryCacheOptions { SizeLimit = Math.Max(1_000, options.Value.RecentVisitorCacheSize) });
    }

    public void Track(Guid productId, IPAddress visitorIp)
    {
        var ip = visitorIp.IsIPv4MappedToIPv6 ? visitorIp.MapToIPv4() : visitorIp;
        var hash = HMACSHA256.HashData(_hashKey, ip.GetAddressBytes());

        var cacheKey = string.Concat(productId.ToString("N"), Convert.ToHexString(hash));
        if (_recentVisitors.TryGetValue(cacheKey, out _))
            return;

        if (_queue.TryEnqueue(new PendingProductView(productId, hash)))
            _recentVisitors.Set(cacheKey, true, new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = RecentVisitorTtl });
    }

    public void Dispose() => _recentVisitors.Dispose();
}
