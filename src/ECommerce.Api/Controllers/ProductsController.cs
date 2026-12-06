using ECommerce.Application.Common.Models;
using ECommerce.Application.Dtos.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.Api.Controllers;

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

    /// <summary>Counts a view of the product (once per visitor IP). Called by the product page.</summary>
    /// <remarks>
    /// Separate from GET so the read stays fast and cacheable. Always answers 202 immediately:
    /// the view is queued and written in the background.
    /// </remarks>
    [HttpPost("{id:guid}/views")]
    [EnableRateLimiting(ApiServiceCollectionExtensions.ViewRateLimit)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public IActionResult RegisterView(Guid id, [FromServices] IProductViewTracker viewTracker)
    {
        var ip = HttpContext.Connection.RemoteIpAddress;
        if (ip is not null && !BotDetector.IsBot(Request.Headers.UserAgent))
            viewTracker.Track(id, ip);

        return Accepted();
    }
}
