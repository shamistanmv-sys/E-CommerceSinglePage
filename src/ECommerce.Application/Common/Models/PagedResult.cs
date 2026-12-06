namespace ECommerce.Application.Common.Models;

/// <param name="IsTotalCapped">
/// True when counting stopped at a limit: the real total is greater than <paramref name="TotalCount"/>
/// (shown as "1000+").
/// </param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, bool IsTotalCapped = false)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public PagedResult<TResult> Map<TResult>(Func<T, TResult> selector) =>
        new(Items.Select(selector).ToList(), Page, PageSize, TotalCount, IsTotalCapped);

    public static PagedResult<T> Empty(int page, int pageSize) => new([], page, pageSize, 0);
}
