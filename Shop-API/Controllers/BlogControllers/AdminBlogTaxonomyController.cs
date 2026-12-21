using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Logics.IServices.IBlogServices;

namespace Shop_API.Controllers.BlogControllers
{
    [Route("api/admin/blog")]
    [ApiController]
    public class AdminBlogTaxonomyController : ControllerBase
    {
        private readonly IBlogTaxonomyService _service;

        public AdminBlogTaxonomyController(IBlogTaxonomyService service) => _service = service;

        [HttpGet("categories")]
        [HasPermission(Permissions.BlogTaxonomyRead)]
        public async Task<ActionResult<List<BlogCategoryDto>>> GetCategories(CancellationToken cancellationToken)
            => Ok(await _service.GetCategoriesAsync(cancellationToken));

        [HttpGet("categories/{id:int}")]
        [HasPermission(Permissions.BlogTaxonomyRead)]
        public async Task<ActionResult<BlogCategoryDto>> GetCategory(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetCategoryAsync(id, cancellationToken));

        [HttpPost("categories")]
        [HasPermission(Permissions.Blog.Categories)]
        public async Task<ActionResult<BlogCategoryDto>> CreateCategory([FromBody] SaveBlogCategoryDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateCategoryAsync(request, cancellationToken);

            return CreatedAtAction(nameof(GetCategory), new { id = result.Id }, result);
        }

        [HttpPut("categories/{id:int}")]
        [HasPermission(Permissions.Blog.Categories)]
        public async Task<ActionResult<BlogCategoryDto>> EditCategory(int id, [FromBody] EditBlogCategoryDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditCategoryAsync(id, request, cancellationToken));

        [HttpDelete("categories/{id:int}")]
        [HasPermission(Permissions.Blog.Categories)]
        public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteCategoryAsync(id, cancellationToken);

            return NoContent();
        }

        [HttpGet("tags")]
        [HasPermission(Permissions.BlogTaxonomyRead)]
        public async Task<ActionResult<PagedResult<BlogTagDto>>> GetTags([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetTagsAsync(page, pageSize, search, cancellationToken));

        [HttpDelete("tags/{id:int}")]
        [HasPermission(Permissions.Blog.Categories)]
        public async Task<IActionResult> DeleteTag(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteTagAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
