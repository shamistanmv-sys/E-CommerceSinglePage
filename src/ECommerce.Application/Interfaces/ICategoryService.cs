using ECommerce.Application.Common.Files;
using ECommerce.Application.Dtos.Categories;
using ECommerce.Application.Dtos.Common;

namespace ECommerce.Application.Interfaces;

public interface ICategoryService
{
    // Public website
    Task<IReadOnlyList<CategoryTreeDto>> GetPublicTreeAsync(CancellationToken cancellationToken);
    Task<CategoryDetailsDto> GetPublicBySlugAsync(string slug, CancellationToken cancellationToken);

    // Administration
    Task<IReadOnlyList<AdminCategoryTreeDto>> GetAdminTreeAsync(CancellationToken cancellationToken);
    Task<AdminCategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<AdminCategoryDto> CreateAsync(UpsertCategoryRequest request, CancellationToken cancellationToken);
    Task<AdminCategoryDto> UpdateAsync(Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken);
    Task ReorderAsync(IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<AdminCategoryDto> SetImageAsync(Guid id, UploadedFile file, CancellationToken cancellationToken);
    Task<AdminCategoryDto> RemoveImageAsync(Guid id, CancellationToken cancellationToken);
}
