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
        [HasPermission(Permissions.BlogAny)]
        public async Task<ActionResult<PagedResult<BlogPostListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] BlogPostStatus? status = null, [FromQuery] int? categoryId = null, [FromQuery] bool mine = false, [FromQuery] bool trash = false, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(User.GetUserId(), page, pageSize, search, status, categoryId, mine, trash, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.BlogAny)]
        public async Task<ActionResult<BlogPostDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Blog.Write)]
        public async Task<ActionResult<BlogPostDto>> Create([FromBody] SaveBlogPostDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        [HasPermission(Permissions.Blog.Write)]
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
}
