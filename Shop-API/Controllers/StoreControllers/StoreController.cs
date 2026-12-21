using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.StoreDTOs;
using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Logics.IServices.IStoreServices;
using Shop_API.Models.AnalyticsModels;

namespace Shop_API.Controllers.StoreControllers
{
    [Route("api/store")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class StoreController : ControllerBase
    {
        private readonly IStoreService _service;
        private readonly IPageViewService _pageViews;

        public StoreController(IStoreService service, IPageViewService pageViews)
        {
            _service = service;
            _pageViews = pageViews;
        }

        private async Task<IActionResult> TrackAsync(PageType type, string slug, CancellationToken cancellationToken)
        {
            var viewer = User.FindFirst("sub")?.Value is { } sub
                ? $"u{sub}"
                : $"ip{HttpContext.Connection.RemoteIpAddress}";

            await _pageViews.TrackAsync(type, slug, viewer, Request.Headers.UserAgent.ToString(), cancellationToken);

            return NoContent();
        }

        [HttpPost("products/{slug}/view")]
        public Task<IActionResult> TrackProduct(string slug, CancellationToken cancellationToken)
            => TrackAsync(PageType.Product, slug, cancellationToken);

        [HttpPost("categories/{slug}/view")]
        public Task<IActionResult> TrackCategory(string slug, CancellationToken cancellationToken)
            => TrackAsync(PageType.Category, slug, cancellationToken);

        [HttpPost("brands/{slug}/view")]
        public Task<IActionResult> TrackBrand(string slug, CancellationToken cancellationToken)
            => TrackAsync(PageType.Brand, slug, cancellationToken);

        [HttpGet("products")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PagedResult<StoreProductListDto>>> GetProducts([FromQuery] int page = 1, [FromQuery] int pageSize = 24, [FromQuery] string? search = null, [FromQuery] string? category = null, [FromQuery] string? brand = null, [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null, [FromQuery] bool inStock = false, [FromQuery] string? sort = null, [FromQuery(Name = "attr")] string[]? attr = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetProductsAsync(page, pageSize, search, category, brand, minPrice, maxPrice, inStock, sort, attr, cancellationToken));

        [HttpGet("filters")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<StoreFiltersDto>> GetFilters([FromQuery] string? category = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetFiltersAsync(category, cancellationToken));

        [HttpGet("products/{slug}")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<StoreProductDto>> GetProduct(string slug, CancellationToken cancellationToken)
            => Ok(await _service.GetProductAsync(slug, cancellationToken));

        [HttpGet("brands")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<IReadOnlyList<StoreBrandDto>>> GetBrands(CancellationToken cancellationToken)
            => Ok(await _service.GetBrandsAsync(cancellationToken));

        [HttpGet("brands/{slug}")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<StoreBrandDto>> GetBrand(string slug, CancellationToken cancellationToken)
            => Ok(await _service.GetBrandAsync(slug, cancellationToken));

        [HttpGet("categories")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<IReadOnlyList<StoreCategoryDto>>> GetCategories(CancellationToken cancellationToken)
            => Ok(await _service.GetCategoryTreeAsync(cancellationToken));

        [HttpGet("categories/{slug}")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<StoreCategoryDto>> GetCategory(string slug, CancellationToken cancellationToken)
            => Ok(await _service.GetCategoryAsync(slug, cancellationToken));
    }
}
