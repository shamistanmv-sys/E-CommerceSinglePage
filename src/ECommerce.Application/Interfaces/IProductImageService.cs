using ECommerce.Application.Common.Files;
using ECommerce.Application.Dtos.Common;
using ECommerce.Application.Dtos.Products;

namespace ECommerce.Application.Interfaces;

public interface IProductImageService
{
    Task<IReadOnlyList<ProductImageDto>> UploadAsync(Guid productId, IReadOnlyList<UploadedFile> files, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductImageDto>> SetMainAsync(Guid productId, Guid imageId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductImageDto>> ReorderAsync(Guid productId, IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductImageDto>> DeleteAsync(Guid productId, Guid imageId, CancellationToken cancellationToken);
}
