namespace ECommerce.Application.Dtos.Dashboard;

public sealed record RecentProductDto(
    Guid Id,
    string Name,
    string Sku,
    decimal Price,
    bool IsActive,
    string? MainImageUrl,
    DateTimeOffset CreatedAt);
