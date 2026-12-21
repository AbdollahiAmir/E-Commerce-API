using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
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

        [HttpGet("{slug}")]
        public async Task<ActionResult<PublicPageDto>> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            var result = await _service.GetPublicAsync(slug, Request.Headers.IfNoneMatch.ToString(), cancellationToken);

            Response.Headers.ETag = result.ETag;
            Response.Headers.CacheControl = "public,max-age=60";

            if (result.NotModified)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            return Ok(result.Page);
        }
    }
}
