using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.SeoDTOs;
using Shop_API.Logics.IServices.ISeoServices;

namespace Shop_API.Controllers.SeoControllers
{
    [Route("api/admin/seo")]
    [ApiController]
    public class SeoController : ControllerBase
    {
        private readonly ISeoService _service;

        public SeoController(ISeoService service)
        {
            _service = service;
        }

        [HttpGet("{target}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<ActionResult<PagedResult<SeoListItemDto>>> GetPaged(SeoTarget target, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool onlyIncomplete = false, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(target, page, pageSize, search, onlyIncomplete, cancellationToken));

        [HttpGet("{target}/{id:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<ActionResult<SeoDto>> GetById(SeoTarget target, int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(target, id, cancellationToken));

        [HttpPut("alt/product-images/{imageId:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<IActionResult> UpdateProductImageAlt(int imageId, [FromBody] SaveAltDto request, CancellationToken cancellationToken)
        {
            await _service.UpdateProductImageAltAsync(imageId, request, cancellationToken);

            return NoContent();
        }

        [HttpPut("alt/variant-images/{imageId:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<IActionResult> UpdateVariantImageAlt(int imageId, [FromBody] SaveAltDto request, CancellationToken cancellationToken)
        {
            await _service.UpdateVariantImageAltAsync(imageId, request, cancellationToken);

            return NoContent();
        }

        [HttpPut("alt/brand-logos/{brandId:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<IActionResult> UpdateBrandLogoAlt(int brandId, [FromBody] SaveAltDto request, CancellationToken cancellationToken)
        {
            await _service.UpdateBrandLogoAltAsync(brandId, request, cancellationToken);

            return NoContent();
        }

        [HttpPut("alt/category-images/{categoryId:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<IActionResult> UpdateCategoryImageAlt(int categoryId, [FromBody] SaveAltDto request, CancellationToken cancellationToken)
        {
            await _service.UpdateCategoryImageAltAsync(categoryId, request, cancellationToken);

            return NoContent();
        }

        [HttpPut("alt/blog-covers/{postId:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<IActionResult> UpdateBlogCoverAlt(int postId, [FromBody] SaveAltDto request, CancellationToken cancellationToken)
        {
            await _service.UpdateBlogCoverAltAsync(postId, request, cancellationToken);

            return NoContent();
        }

        [HttpPut("{target}/{id:int}")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<ActionResult<SeoDto>> Update(SeoTarget target, int id, [FromBody] SaveSeoDto request, CancellationToken cancellationToken)
            => Ok(await _service.UpdateAsync(target, id, request, cancellationToken));
    }
}