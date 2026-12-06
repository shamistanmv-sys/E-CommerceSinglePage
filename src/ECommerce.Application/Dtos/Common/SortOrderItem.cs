namespace ECommerce.Application.Dtos.Common;

/// <summary>One entry of a reorder request (categories, product images).</summary>
public sealed record SortOrderItem(Guid Id, int SortOrder);
