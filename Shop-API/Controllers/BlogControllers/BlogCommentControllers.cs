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
    [Route("api/blog/{slug}/comments")]
    [ApiController]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class BlogCommentsController : ControllerBase
    {
        private readonly IBlogCommentService _service;

        public BlogCommentsController(IBlogCommentService service) => _service = service;

        [HttpGet]
        [AllowAnonymous]
        [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PagedResult<PublicBlogCommentDto>>> Get(string slug, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPublicAsync(slug, page, pageSize, cancellationToken));

        [HttpPost]
        [Authorize]
        [EnableRateLimiting(RateLimitPolicies.Comments)]
        public async Task<ActionResult<BlogCommentCreatedDto>> Create(string slug, [FromBody] SaveBlogCommentDto request, CancellationToken cancellationToken)
            => Ok(await _service.CreateAsync(User.GetUserId(), slug, request, cancellationToken));
    }

    [Route("api/admin/blog/comments")]
    [ApiController]
    public class AdminBlogCommentsController : ControllerBase
    {
        private readonly IBlogCommentService _service;

        public AdminBlogCommentsController(IBlogCommentService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Blog.Comments)]
        public async Task<ActionResult<PagedResult<BlogCommentAdminDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] BlogCommentStatus? status = null, [FromQuery] int? postId = null, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, status, postId, search, cancellationToken));

        [HttpPost("{id:int}/approve")]
        [HasPermission(Permissions.Blog.Comments)]
        public async Task<ActionResult<BlogCommentAdminDto>> Approve(int id, CancellationToken cancellationToken)
            => Ok(await _service.ApproveAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost("{id:int}/reject")]
        [HasPermission(Permissions.Blog.Comments)]
        public async Task<ActionResult<BlogCommentAdminDto>> Reject(int id, CancellationToken cancellationToken)
            => Ok(await _service.RejectAsync(User.GetUserId(), id, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Blog.Comments)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
