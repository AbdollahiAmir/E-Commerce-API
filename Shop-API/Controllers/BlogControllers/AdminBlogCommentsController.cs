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
