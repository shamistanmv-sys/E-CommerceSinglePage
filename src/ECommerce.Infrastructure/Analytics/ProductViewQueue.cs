using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace ECommerce.Infrastructure.Analytics;

/// <summary>A queued (product, hashed visitor) pair.</summary>
internal readonly record struct PendingProductView(Guid ProductId, byte[] VisitorHash);

/// <summary>
/// Bounded in-memory queue between the HTTP requests (writers) and <see cref="ProductViewFlushService"/> (reader).
/// Bounded + DropWrite: a traffic spike can never grow memory or slow requests down; at worst some views are not counted.
/// </summary>
internal sealed class ProductViewQueue(IOptions<ProductViewOptions> options)
{
    private readonly Channel<PendingProductView> _channel = Channel.CreateBounded<PendingProductView>(
        new BoundedChannelOptions(Math.Max(100, options.Value.QueueCapacity))
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false,
        });

    public bool TryEnqueue(PendingProductView view) => _channel.Writer.TryWrite(view);

    public ChannelReader<PendingProductView> Reader => _channel.Reader;
}
