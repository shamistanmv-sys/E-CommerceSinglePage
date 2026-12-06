namespace ECommerce.Api.Infrastructure;

/// <summary>Cheap User-Agent check so crawlers and monitoring tools do not inflate view counters.</summary>
internal static class BotDetector
{
    private static readonly string[] Markers = ["bot", "crawl", "spider", "slurp", "headless", "lighthouse", "preview"];

    public static bool IsBot(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent)
        || Markers.Any(marker => userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase));
}
