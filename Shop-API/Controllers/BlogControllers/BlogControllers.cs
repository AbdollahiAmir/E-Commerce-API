using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        public async Task<ActionResult<PagedResult<BlogPostListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] BlogPostStatus? status = null, [FromQuery] bool mine = false, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, status, mine ? User.GetUserId() : null, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Blog.View)]
        public async Task<ActionResult<BlogPostDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(id, cancellationToken));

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
        public async Task<ActionResult<BlogPostDto>> Publish(int id, CancellationToken cancellationToken)
            => Ok(await _service.PublishAsync(User.GetUserId(), id, cancellationToken));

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
    }

    [Route("api/blog")]
    [ApiController]
    [AllowAnonymous]
    public class BlogController : ControllerBase
    {
        private readonly IBlogService _service;

        public BlogController(IBlogService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<PublicBlogPostListDto>>> GetPublished([FromQuery] int page = 1, [FromQuery] int pageSize = 12, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPublishedPagedAsync(page, pageSize, search, cancellationToken));

        [HttpGet("{slug}")]
        public async Task<ActionResult<PublicBlogPostDto>> GetBySlug(string slug, CancellationToken cancellationToken)
            => Ok(await _service.GetPublishedBySlugAsync(slug, cancellationToken));
    }
}
