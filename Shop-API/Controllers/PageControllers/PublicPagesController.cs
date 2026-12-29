using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using Shop_API.Logics.IServices.IPageServices;

namespace Shop_API.Controllers.PageControllers
{
    [Route("api/pages")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class PublicPagesController : ControllerBase
    {
        private readonly IPageService _service;
        public PublicPagesController(IPageService service) => _service = service;

        [HttpGet("system/{systemKey}")]
        public async Task<IActionResult> GetSystemPage(string systemKey, CancellationToken cancellationToken)
        {
            var page = await _service.GetSystemPublicAsync(systemKey, cancellationToken);
            Response.Headers.CacheControl = "public,max-age=60";
            return Ok(page);
        }

        [HttpGet("{slug}")]
        public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            var page = await _service.GetPublicAsync(slug, cancellationToken);
            Response.Headers.CacheControl = "public,max-age=60";
            return Ok(page);
        }
    }
}