using ECommerce.Api.Infrastructure;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Dtos.Common;
using ECommerce.Application.Dtos.Products;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

[Route("api/admin/products")]
[Tags("Admin: Products")]
public sealed class AdminProductsController(IProductService products, IProductImageService images) : AdminControllerBase
{
    /// <summary>Paged product list for administration (includes inactive products).</summary>
    [HttpGet]
    public Task<PagedResult<AdminProductListItemDto>> GetList([FromQuery] AdminProductQuery query, CancellationToken cancellationToken) =>
        products.GetAdminListAsync(query, cancellationToken);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AdminProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminProductDto> GetById(Guid id, CancellationToken cancellationToken) =>
        products.GetByIdAsync(id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<AdminProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminProductDto>> Create(UpsertProductRequest request, CancellationToken cancellationToken)
    {
        var created = await products.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<AdminProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminProductDto> Update(Guid id, UpsertProductRequest request, CancellationToken cancellationToken) =>
        products.UpdateAsync(id, request, cancellationToken);

    /// <summary>Permanently deletes the product and its images. Use isActive = false to only hide it.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await products.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Uploads one or more images (JPG, PNG, WEBP; max. 5 MB each).</summary>
    [HttpPost("{id:guid}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    [ProducesResponseType<IReadOnlyList<ProductImageDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IReadOnlyList<ProductImageDto>> UploadImages(Guid id, IFormFileCollection files, CancellationToken cancellationToken)
    {
        var uploads = files.ToUploadedFiles();
        try
        {
            return await images.UploadAsync(id, uploads, cancellationToken);
        }
        finally
        {
            await uploads.DisposeAllAsync();
        }
    }

    [HttpPut("{id:guid}/images/{imageId:guid}/main")]
    public Task<IReadOnlyList<ProductImageDto>> SetMainImage(Guid id, Guid imageId, CancellationToken cancellationToken) =>
        images.SetMainAsync(id, imageId, cancellationToken);

    [HttpPut("{id:guid}/images/order")]
    public Task<IReadOnlyList<ProductImageDto>> ReorderImages(Guid id, IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken) =>
        images.ReorderAsync(id, items, cancellationToken);

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public Task<IReadOnlyList<ProductImageDto>> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken) =>
        images.DeleteAsync(id, imageId, cancellationToken);
}
