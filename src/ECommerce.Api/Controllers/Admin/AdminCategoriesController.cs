using ECommerce.Api.Infrastructure;
using ECommerce.Application.Dtos.Categories;
using ECommerce.Application.Dtos.Common;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

[Route("api/admin/categories")]
[Tags("Admin: Categories")]
public sealed class AdminCategoriesController(ICategoryService categories) : AdminControllerBase
{
    /// <summary>Full category tree including inactive categories.</summary>
    [HttpGet]
    public Task<IReadOnlyList<AdminCategoryTreeDto>> GetTree(CancellationToken cancellationToken) =>
        categories.GetAdminTreeAsync(cancellationToken);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminCategoryDto> GetById(Guid id, CancellationToken cancellationToken) =>
        categories.GetByIdAsync(id, cancellationToken);

    /// <summary>Creates a root category (parentId = null) or a subcategory.</summary>
    [HttpPost]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminCategoryDto>> Create(UpsertCategoryRequest request, CancellationToken cancellationToken)
    {
        var created = await categories.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminCategoryDto> Update(Guid id, UpsertCategoryRequest request, CancellationToken cancellationToken) =>
        categories.UpdateAsync(id, request, cancellationToken);

    /// <summary>Changes the display order of sibling categories.</summary>
    [HttpPut("order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reorder(IReadOnlyList<SortOrderItem> items, CancellationToken cancellationToken)
    {
        await categories.ReorderAsync(items, cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes an empty category. Returns 409 when it still has subcategories or products.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await categories.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Uploads (replaces) the category image.</summary>
    [HttpPost("{id:guid}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<AdminCategoryDto> UploadImage(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        var uploads = new[] { file }.ToUploadedFiles();
        try
        {
            return await categories.SetImageAsync(id, uploads[0], cancellationToken);
        }
        finally
        {
            await uploads.DisposeAllAsync();
        }
    }

    [HttpDelete("{id:guid}/image")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    public Task<AdminCategoryDto> RemoveImage(Guid id, CancellationToken cancellationToken) =>
        categories.RemoveImageAsync(id, cancellationToken);
}
