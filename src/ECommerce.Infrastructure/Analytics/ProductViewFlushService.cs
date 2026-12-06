using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace ECommerce.Infrastructure.Analytics;

/// <summary>
/// Writes queued product views in batches: one SQL statement per batch inserts the new (product, visitor)
/// rows and increases <c>products.view_count</c> only by the rows that were really new.
/// </summary>
internal sealed class ProductViewFlushService(
    ProductViewQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<ProductViewOptions> options,
    ILogger<ProductViewFlushService> logger) : BackgroundService
{
    // ON CONFLICT DO NOTHING makes repeated visitors a no-op (also across app restarts and servers);
    // the JOIN skips products that were deleted or deactivated meanwhile. Concurrency-safe: no read-modify-write.
    private const string FlushSql = """
        WITH input AS (
            SELECT DISTINCT t.product_id, t.visitor_hash
            FROM unnest(@product_ids, @visitor_hashes) AS t(product_id, visitor_hash)
        ),
        inserted AS (
            INSERT INTO product_views (product_id, visitor_hash, created_at)
            SELECT i.product_id, i.visitor_hash, now()
            FROM input i
            JOIN products p ON p.id = i.product_id AND p.is_active
            ON CONFLICT DO NOTHING
            RETURNING product_id
        ),
        counts AS (
            SELECT product_id, count(*)::int AS added FROM inserted GROUP BY product_id
        )
        UPDATE products p
        SET view_count = p.view_count + c.added
        FROM counts c
        WHERE p.id = c.product_id
        """;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batchSize = Math.Max(1, options.Value.BatchSize);
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.FlushIntervalSeconds));
        var batch = new List<PendingProductView>(batchSize);

        try
        {
            while (await queue.Reader.WaitToReadAsync(stoppingToken))
            {
                // Collect for a short while so many views become one statement,
                // then drain the whole queue in batches (keeps up with traffic spikes).
                await Task.Delay(interval, stoppingToken);
                do
                {
                    while (batch.Count < batchSize && queue.Reader.TryRead(out var view))
                        batch.Add(view);
                    await FlushAsync(batch, CancellationToken.None);
                }
                while (queue.Reader.Count > 0);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down: write what is still queued (best effort).
            while (queue.Reader.TryRead(out var view))
            {
                batch.Add(view);
                if (batch.Count >= batchSize)
                    await FlushAsync(batch, CancellationToken.None);
            }
            await FlushAsync(batch, CancellationToken.None);
        }
    }

    private async Task FlushAsync(List<PendingProductView> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
            return;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await db.Database.ExecuteSqlRawAsync(FlushSql,
                [
                    new NpgsqlParameter("product_ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = batch.Select(v => v.ProductId).ToArray() },
                    new NpgsqlParameter("visitor_hashes", NpgsqlDbType.Array | NpgsqlDbType.Bytea) { Value = batch.Select(v => v.VisitorHash).ToArray() },
                ],
                cancellationToken);
        }
        catch (Exception ex)
        {
            // A view counter must never take the site down: log and drop this batch.
            logger.LogWarning(ex, "Could not save {Count} product views", batch.Count);
        }
        finally
        {
            batch.Clear();
        }
    }
}
