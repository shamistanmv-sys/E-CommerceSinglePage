using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Files;
using ECommerce.Application.Common.Options;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Dtos.Common;
using ECommerce.Application.Dtos.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Catalog;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Services;

internal sealed class ProductImageService(
    IApplicationDbContext db,
    IFileStorage fileStorage,
    IValidator<IReadOnlyList<SortOrderItem>> sortValidator,
    IOptions<FileUploadOptions> uploadOptions) : IProductImageService
{
    public async Task<IReadOnlyList<ProductImageDto>> UploadAsync(
        Guid productId, IReadOnlyList<UploadedFile> files, CancellationToken cancellationToken)
    {
        if (files.Count == 0)
            throw new RequestValidationException("files", "Product.ImagesRequired");

        var product = await LoadAsync(productId, cancellationToken);
        if (product.Images.Count + files.Count > Product.MaxImages)
            throw new RequestValidationException("files", "Product.TooManyImages",
                ("Max", Product.MaxImages), ("Current", product.Images.Count));

        // Validate everything first, so an invalid file does not leave half of the batch stored.
        var extensions = new List<string>(files.Count);
        foreach (var file in files)
            extensions.Add(await ImageFileInspector.ValidateAsync(file, uploadOptions.Value.MaxImageSizeBytes, cancellationToken));

        var savedKeys = new List<string>(files.Count);
        try
        {
            for (var i = 0; i < files.Count; i++)
            {
                var key = await fileStorage.SaveAsync(files[i].Content, $"products/{productId:N}", extensions[i], cancellationToken);
                savedKeys.Add(key);
                product.AddImage(key, product.Name);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Compensate: remove files that were written for a failed batch.
            foreach (var key in savedKeys)
                await fileStorage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        return Map(product);
    }

    public async Task<IReadOnlyList<ProductImageDto>> SetMainAsync(Guid productId, Guid imageId, CancellationToken cancellationToken)
    {
        var product = await LoadAsync(productId, cancellationToken);
        EnsureImageExists(product, imageId);

        product.SetMainImage(imageId);
        await db.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<IReadOnlyList<ProductImageDto>> ReorderAsync(
        Guid productId, IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken)
    {
        await sortValidator.EnsureValidAsync(items, cancellationToken);
        var product = await LoadAsync(productId, cancellationToken);

        foreach (var item in items)
        {
            var image = product.Images.FirstOrDefault(i => i.Id == item.Id) ?? throw ImageNotFound(item.Id);
            image.SetSortOrder(item.SortOrder);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task<IReadOnlyList<ProductImageDto>> DeleteAsync(Guid productId, Guid imageId, CancellationToken cancellationToken)
    {
        var product = await LoadAsync(productId, cancellationToken);
        EnsureImageExists(product, imageId);

        var removed = product.RemoveImage(imageId);
        db.ProductImages.Remove(removed);
        await db.SaveChangesAsync(cancellationToken);

        await fileStorage.DeleteAsync(removed.StorageKey, cancellationToken);
        return Map(product);
    }

    private static NotFoundException ImageNotFound(Guid imageId) => new("NotFound.ProductImage", ("Key", imageId));

    private async Task<Product> LoadAsync(Guid productId, CancellationToken cancellationToken) =>
        await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId, cancellationToken)
        ?? throw new NotFoundException("NotFound.Product", ("Key", productId));

    private static void EnsureImageExists(Product product, Guid imageId)
    {
        if (product.Images.All(i => i.Id != imageId))
            throw ImageNotFound(imageId);
    }

    private IReadOnlyList<ProductImageDto> Map(Product product) =>
        product.Images.OrderBy(i => i.SortOrder)
            .Select(i => new ProductImageDto(i.Id, fileStorage.GetPublicUrl(i.StorageKey), i.AltText, i.IsMain, i.SortOrder))
            .ToList();
}
