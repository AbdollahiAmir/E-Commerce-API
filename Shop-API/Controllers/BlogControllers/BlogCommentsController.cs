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
}
