namespace ECommerce.Application.Dtos.Dashboard;

public sealed record DashboardDto(
    int TotalProducts,
    int ActiveProducts,
    int FeaturedProducts,
    int OutOfStockProducts,
    int LowStockProducts,
    int LowStockThreshold,
    int TotalCategories,
    int ActiveCategories,
    int UnreadMessages,
    IReadOnlyList<RecentProductDto> RecentProducts);
