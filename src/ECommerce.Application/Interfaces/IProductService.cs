using ECommerce.Application.Common.Models;
using ECommerce.Application.Dtos.Products;

namespace ECommerce.Application.Interfaces;

public interface IProductService
{
    // Public website
    Task<PagedResult<ProductListItemDto>> GetPublicListAsync(ProductQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductListItemDto>> GetFeaturedAsync(int take, CancellationToken cancellationToken);
    Task<ProductDetailsDto> GetPublicBySlugAsync(string slug, CancellationToken cancellationToken);

    // Administration
    Task<PagedResult<AdminProductListItemDto>> GetAdminListAsync(AdminProductQuery query, CancellationToken cancellationToken);
    Task<AdminProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<AdminProductDto> CreateAsync(UpsertProductRequest request, CancellationToken cancellationToken);
    Task<AdminProductDto> UpdateAsync(Guid id, UpsertProductRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
