using ECommerce.Api.Infrastructure;
using ECommerce.Application.Catalog.Categories;
using ECommerce.Application.Catalog.Products;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Contact;
using ECommerce.Application.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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

[ApiController]
[Route("api/products")]
[Produces("application/json")]
[Tags("Public: Products")]
public sealed class ProductsController(IProductService products) : ControllerBase
{
    /// <summary>Paged product list with search, filtering and sorting.</summary>
    /// <remarks>sort: newest | price_asc | price_desc | name_asc | name_desc</remarks>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<ProductListItemDto>> GetList([FromQuery] ProductQuery query, CancellationToken cancellationToken) =>
        products.GetPublicListAsync(query, cancellationToken);

    /// <summary>Featured products for the home page.</summary>
    [HttpGet("featured")]
    public Task<IReadOnlyList<ProductListItemDto>> GetFeatured([FromQuery] int take = 8, CancellationToken cancellationToken = default) =>
        products.GetFeaturedAsync(take, cancellationToken);

    /// <summary>Product details by slug.</summary>
    [HttpGet("{slug}")]
    [ProducesResponseType<ProductDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ProductDetailsDto> GetBySlug(string slug, CancellationToken cancellationToken) =>
        products.GetPublicBySlugAsync(slug, cancellationToken);
}

[ApiController]
[Route("api/settings")]
[Produces("application/json")]
[Tags("Public: Settings")]
public sealed class SettingsController(ISiteSettingsService settings) : ControllerBase
{
    /// <summary>Public site settings (theme colour) — loaded by the web app on start.</summary>
    [HttpGet]
    public Task<SiteSettingsDto> Get(CancellationToken cancellationToken) => settings.GetAsync(cancellationToken);
}

[ApiController]
[Route("api/contact")]
[Produces("application/json")]
[Tags("Public: Contact")]
public sealed class ContactController(IContactService contact) : ControllerBase
{
    /// <summary>Submits a message from the "Contact us" form.</summary>
    [HttpPost]
    [EnableRateLimiting(ApiServiceCollectionExtensions.ContactRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateContactMessageRequest request, CancellationToken cancellationToken)
    {
        await contact.CreateAsync(request, cancellationToken);
        return NoContent();
    }
}
