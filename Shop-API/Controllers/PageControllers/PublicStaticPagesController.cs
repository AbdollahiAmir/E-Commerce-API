using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IPageServices;

namespace Shop_API.Controllers.PageControllers
{
    [Route("api/static-pages")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class PublicStaticPagesController : ControllerBase
    {
        private readonly IStaticPageService _service;

        public PublicStaticPagesController(IStaticPageService service) => _service = service;

        [HttpGet("{page}")]
        public async Task<ActionResult<StaticPageContentDto>> Get(string page, CancellationToken cancellationToken)
        {
            var result = await _service.GetPublicAsync(page, Request.Headers.IfNoneMatch.ToString(), cancellationToken);

            Response.Headers.ETag = result.ETag;
            Response.Headers.CacheControl = "public,max-age=0,must-revalidate";

            if (result.NotModified)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            return Ok(result.Content);
        }
    }
}
