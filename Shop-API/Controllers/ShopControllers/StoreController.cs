using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.StoreDTOs;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/store")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class StoreController : ControllerBase
    {
        private readonly IStoreService _service;

        public StoreController(IStoreService service) => _service = service;

        [HttpGet("products")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PagedResult<StoreProductListDto>>> GetProducts([FromQuery] int page = 1, [FromQuery] int pageSize = 24, [FromQuery] string? search = null, [FromQuery] string? category = null, [FromQuery] string? brand = null, [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null, [FromQuery] bool inStock = false, [FromQuery] string? sort = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetProductsAsync(page, pageSize, search, category, brand, minPrice, maxPrice, inStock, sort, cancellationToken));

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
