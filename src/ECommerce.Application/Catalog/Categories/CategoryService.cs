using ECommerce.Application.Common;
using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Files;
using ECommerce.Application.Common.Validation;
using ECommerce.Domain.Catalog;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Catalog.Categories;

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

internal sealed class CategoryService(
    IApplicationDbContext db,
    ICategoryTreeProvider treeProvider,
    IFileStorage fileStorage,
    IValidator<UpsertCategoryRequest> upsertValidator,
    IValidator<IReadOnlyList<SortOrderItem>> sortValidator,
    IOptions<FileUploadOptions> uploadOptions) : ICategoryService
{
    private const string EntityName = "Kateqoriya";

    public async Task<IReadOnlyList<CategoryTreeDto>> GetPublicTreeAsync(CancellationToken cancellationToken)
    {
        var tree = await treeProvider.GetAsync(cancellationToken);
        var counts = await GetDirectProductCountsAsync(activeOnly: true, cancellationToken);

        CategoryTreeDto Map(CategoryNode node) => new(
            node.Id,
            node.Name,
            node.Slug,
            node.Description,
            ImageUrl(node.ImageKey),
            CountSubtree(tree, node.Id, counts, activeOnly: true),
            tree.GetChildren(node.Id).Where(c => c.IsActive).Select(Map).ToList());

        return tree.Roots.Where(r => r.IsActive).Select(Map).ToList();
    }

    public async Task<CategoryDetailsDto> GetPublicBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var tree = await treeProvider.GetAsync(cancellationToken);
        var node = tree.FindBySlug(slug);
        if (node is null || !tree.IsVisible(node.Id))
            throw NotFoundException.For(EntityName, slug);

        var counts = await GetDirectProductCountsAsync(activeOnly: true, cancellationToken);

        return new CategoryDetailsDto(
            node.Id,
            node.Name,
            node.Slug,
            node.Description,
            ImageUrl(node.ImageKey),
            CountSubtree(tree, node.Id, counts, activeOnly: true),
            tree.GetPath(node.Id).Select(n => new BreadcrumbDto(n.Name, n.Slug)).ToList(),
            tree.GetChildren(node.Id)
                .Where(c => c.IsActive)
                .Select(c => new CategorySummaryDto(c.Id, c.Name, c.Slug, ImageUrl(c.ImageKey),
                    CountSubtree(tree, c.Id, counts, activeOnly: true)))
                .ToList());
    }

    public async Task<IReadOnlyList<AdminCategoryTreeDto>> GetAdminTreeAsync(CancellationToken cancellationToken)
    {
        var tree = await treeProvider.GetAsync(cancellationToken);
        var counts = await GetDirectProductCountsAsync(activeOnly: false, cancellationToken);

        AdminCategoryTreeDto Map(CategoryNode node) => new(
            node.Id,
            node.ParentId,
            node.Name,
            node.Slug,
            ImageUrl(node.ImageKey),
            node.SortOrder,
            node.IsActive,
            counts.GetValueOrDefault(node.Id),
            tree.GetChildren(node.Id).Select(Map).ToList());

        return tree.Roots.Select(Map).ToList();
    }

    public async Task<AdminCategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);
        return await ToAdminDtoAsync(category, cancellationToken);
    }

    public async Task<AdminCategoryDto> CreateAsync(UpsertCategoryRequest request, CancellationToken cancellationToken)
    {
        await upsertValidator.EnsureValidAsync(request, cancellationToken);
        var tree = await treeProvider.GetAsync(cancellationToken);

        if (request.ParentId.HasValue && tree.Find(request.ParentId.Value) is null)
            throw new RequestValidationException("parentId", "Seçilmiş valideyn kateqoriya mövcud deyil.");

        var slug = await ResolveSlugAsync(request, excludeId: null, cancellationToken);
        var sortOrder = request.SortOrder ?? NextSortOrder(tree, request.ParentId);

        var category = new Category(request.Name, slug, request.ParentId, request.Description, sortOrder, request.IsActive);
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        treeProvider.Invalidate();

        return await ToAdminDtoAsync(category, cancellationToken);
    }

    public async Task<AdminCategoryDto> UpdateAsync(Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken)
    {
        await upsertValidator.EnsureValidAsync(request, cancellationToken);
        var category = await FindAsync(id, cancellationToken);
        var tree = await treeProvider.GetAsync(cancellationToken);

        if (request.ParentId.HasValue)
        {
            if (tree.Find(request.ParentId.Value) is null)
                throw new RequestValidationException("parentId", "Seçilmiş valideyn kateqoriya mövcud deyil.");

            // Prevent cycles: the new parent must not be this category or any of its descendants.
            if (tree.IsInSubtree(request.ParentId.Value, id))
                throw new RequestValidationException("parentId",
                    "Kateqoriya özünün və ya öz alt kateqoriyasının altına köçürülə bilməz.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) && request.Name.Trim() == category.Name
            ? category.Slug // keep existing URLs stable when nothing relevant changed
            : await ResolveSlugAsync(request, excludeId: id, cancellationToken);

        var parentChanged = category.ParentId != request.ParentId;
        var sortOrder = request.SortOrder
                        ?? (parentChanged ? NextSortOrder(tree, request.ParentId) : category.SortOrder);

        category.Update(request.Name, slug, request.ParentId, request.Description, sortOrder, request.IsActive);
        await db.SaveChangesAsync(cancellationToken);
        treeProvider.Invalidate();

        return await ToAdminDtoAsync(category, cancellationToken);
    }

    public async Task ReorderAsync(IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken)
    {
        await sortValidator.EnsureValidAsync(items, cancellationToken);

        var ids = items.Select(i => i.Id).ToList();
        var categories = await db.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);
        if (categories.Count != ids.Count)
            throw new NotFoundException("Siyahıdakı kateqoriyalardan biri tapılmadı.");

        foreach (var item in items)
            categories.Single(c => c.Id == item.Id).SetSortOrder(item.SortOrder);

        await db.SaveChangesAsync(cancellationToken);
        treeProvider.Invalidate();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);

        if (await db.Categories.AnyAsync(c => c.ParentId == id, cancellationToken))
            throw new ConflictException(
                "Bu kateqoriyanın alt kateqoriyaları var. Əvvəlcə onları silin və ya köçürün, yaxud kateqoriyanı deaktiv edin.");

        if (await db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            throw new ConflictException(
                "Bu kateqoriyada məhsullar var. Əvvəlcə məhsulları başqa kateqoriyaya köçürün, yaxud kateqoriyanı deaktiv edin.");

        var imageKey = category.ImageKey;
        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        treeProvider.Invalidate();

        if (imageKey is not null)
            await fileStorage.DeleteAsync(imageKey, cancellationToken);
    }

    public async Task<AdminCategoryDto> SetImageAsync(Guid id, UploadedFile file, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);
        var extension = await ImageFileInspector.ValidateAsync(file, uploadOptions.Value.MaxImageSizeBytes, cancellationToken);

        var oldKey = category.ImageKey;
        var newKey = await fileStorage.SaveAsync(file.Content, $"categories/{id:N}", extension, cancellationToken);
        category.SetImage(newKey);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await fileStorage.DeleteAsync(newKey, CancellationToken.None);
            throw;
        }

        treeProvider.Invalidate();
        if (oldKey is not null)
            await fileStorage.DeleteAsync(oldKey, cancellationToken);

        return await ToAdminDtoAsync(category, cancellationToken);
    }

    public async Task<AdminCategoryDto> RemoveImageAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);
        var oldKey = category.ImageKey;
        if (oldKey is not null)
        {
            category.SetImage(null);
            await db.SaveChangesAsync(cancellationToken);
            treeProvider.Invalidate();
            await fileStorage.DeleteAsync(oldKey, cancellationToken);
        }

        return await ToAdminDtoAsync(category, cancellationToken);
    }

    private async Task<Category> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
        ?? throw NotFoundException.For(EntityName, id);

    private Task<string> ResolveSlugAsync(UpsertCategoryRequest request, Guid? excludeId, CancellationToken cancellationToken) =>
        SlugService.ResolveAsync(
            request.Slug,
            request.Name,
            Category.SlugMaxLength,
            slug => db.Categories.AnyAsync(c => c.Slug == slug && c.Id != excludeId, cancellationToken));

    private static int NextSortOrder(CategoryTreeSnapshot tree, Guid? parentId)
    {
        var siblings = parentId.HasValue ? tree.GetChildren(parentId.Value) : tree.Roots;
        return siblings.Count == 0 ? 0 : siblings.Max(s => s.SortOrder) + 1;
    }

    private async Task<Dictionary<Guid, int>> GetDirectProductCountsAsync(bool activeOnly, CancellationToken cancellationToken) =>
        await db.Products
            .Where(p => !activeOnly || p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

    private static int CountSubtree(CategoryTreeSnapshot tree, Guid id, Dictionary<Guid, int> directCounts, bool activeOnly) =>
        tree.GetSubtreeIds(id, activeOnly).Sum(directCounts.GetValueOrDefault);

    private async Task<AdminCategoryDto> ToAdminDtoAsync(Category category, CancellationToken cancellationToken)
    {
        var productCount = await db.Products.CountAsync(p => p.CategoryId == category.Id, cancellationToken);
        var childCount = await db.Categories.CountAsync(c => c.ParentId == category.Id, cancellationToken);

        return new AdminCategoryDto(
            category.Id,
            category.ParentId,
            category.Name,
            category.Slug,
            category.Description,
            ImageUrl(category.ImageKey),
            category.SortOrder,
            category.IsActive,
            productCount,
            childCount,
            category.CreatedAt,
            category.UpdatedAt);
    }

    private string? ImageUrl(string? key) => key is null ? null : fileStorage.GetPublicUrl(key);
}
