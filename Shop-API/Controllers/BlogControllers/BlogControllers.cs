using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.BlogDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Models.BlogModels;

namespace Shop_API.Controllers.BlogControllers
{
    [Route("api/admin/blog")]
    [ApiController]
    public class AdminBlogController : ControllerBase
    {
        private readonly IBlogService _service;

        public AdminBlogController(IBlogService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Blog.View)]
        public async Task<ActionResult<PagedResult<BlogPostListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] BlogPostStatus? status = null, [FromQuery] int? categoryId = null, [FromQuery] bool mine = false, [FromQuery] bool trash = false, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(User.GetUserId(), page, pageSize, search, status, categoryId, mine, trash, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Blog.View)]
        public async Task<ActionResult<BlogPostDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Blog.Create)]
        public async Task<ActionResult<BlogPostDto>> Create([FromBody] SaveBlogPostDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        [HasPermission(Permissions.Blog.Edit)]
        public async Task<ActionResult<BlogPostDto>> Edit(int id, [FromBody] EditBlogPostDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(User.GetUserId(), id, request, cancellationToken));

        [HttpPost("{id:int}/publish")]
        [HasPermission(Permissions.Blog.Publish)]
        public async Task<ActionResult<BlogPostDto>> Publish(int id, [FromBody] PublishBlogPostDto? request, CancellationToken cancellationToken)
            => Ok(await _service.PublishAsync(User.GetUserId(), id, request?.PublishAt, cancellationToken));

        [HttpPost("{id:int}/unpublish")]
        [HasPermission(Permissions.Blog.Publish)]
        public async Task<ActionResult<BlogPostDto>> Unpublish(int id, CancellationToken cancellationToken)
            => Ok(await _service.UnpublishAsync(User.GetUserId(), id, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Blog.Delete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(User.GetUserId(), id, cancellationToken);

            return NoContent();
        }

        [HttpPost("{id:int}/restore")]
        [HasPermission(Permissions.Blog.Delete)]
        public async Task<ActionResult<BlogPostDto>> Restore(int id, CancellationToken cancellationToken)
            => Ok(await _service.RestoreAsync(User.GetUserId(), id, cancellationToken));

        [HttpDelete("{id:int}/permanent")]
        [HasPermission(Permissions.Blog.Delete)]
        public async Task<IActionResult> PermanentDelete(int id, CancellationToken cancellationToken)
        {
            await _service.PermanentDeleteAsync(User.GetUserId(), id, cancellationToken);

            return NoContent();
        }
    }

    [Route("api/blog")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class BlogController : ControllerBase
    {
        private readonly IBlogService _service;

        private readonly IBlogTaxonomyService _taxonomy;

        public BlogController(IBlogService service, IBlogTaxonomyService taxonomy)
        {
            _service = service;
            _taxonomy = taxonomy;
        }

        [HttpGet]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PagedResult<PublicBlogPostListDto>>> GetPublished([FromQuery] int page = 1, [FromQuery] int pageSize = 12, [FromQuery] string? search = null, [FromQuery] string? category = null, [FromQuery] string? tag = null, [FromQuery] string? sort = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPublishedPagedAsync(page, pageSize, search, category, tag, sort, cancellationToken));

        [HttpGet("categories")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<List<PublicBlogCategoryDto>>> GetCategories(CancellationToken cancellationToken)
            => Ok(await _taxonomy.GetPublicCategoriesAsync(cancellationToken));

        [HttpGet("tags")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<List<PublicBlogTagDto>>> GetTags([FromQuery] int limit = 30, CancellationToken cancellationToken = default)
            => Ok(await _taxonomy.GetPublicTagsAsync(limit, cancellationToken));

        [HttpPost("{slug}/view")]
        public async Task<IActionResult> RegisterView(string slug, CancellationToken cancellationToken)
        {
            var viewer = User.FindFirst("sub")?.Value is { } sub
                ? $"u{sub}"
                : $"ip{HttpContext.Connection.RemoteIpAddress}";

            await _service.RegisterViewAsync(slug, viewer, cancellationToken);

            return NoContent();
        }

        [HttpGet("{slug}")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PublicBlogPostDto>> GetBySlug(string slug, CancellationToken cancellationToken)
            => Ok(await _service.GetPublishedBySlugAsync(slug, cancellationToken));
    }
}
