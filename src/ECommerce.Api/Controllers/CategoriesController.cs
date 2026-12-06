using ECommerce.Application.Dtos.Categories;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
[Tags("Public: Categories")]
public sealed class CategoriesController(ICategoryService categories) : ControllerBase
{
    /// <summary>Active category tree for navigation.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CategoryTreeDto>> GetTree(CancellationToken cancellationToken) =>
        categories.GetPublicTreeAsync(cancellationToken);

    /// <summary>Category details with breadcrumbs and direct subcategories.</summary>
    [HttpGet("{slug}")]
    [ProducesResponseType<CategoryDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<CategoryDetailsDto> GetBySlug(string slug, CancellationToken cancellationToken) =>
        categories.GetPublicBySlugAsync(slug, cancellationToken);
}
