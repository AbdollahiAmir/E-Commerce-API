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
    [Route("api/pages-info")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class PagesInfoController : ControllerBase
    {
        private readonly IPageService _service;

        public PagesInfoController(IPageService service) => _service = service;

        [HttpGet("slugs")]
        public async Task<ActionResult<List<PageSlugDto>>> GetSlugs(CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "public,max-age=300";

            return Ok(await _service.GetPublishedSlugsAsync(cancellationToken));
        }

        [HttpGet("menu")]
        public async Task<ActionResult<List<PageMenuItemDto>>> GetMenu(CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "public,max-age=60";

            return Ok(await _service.GetMenuAsync(cancellationToken));
        }

        [HttpGet("config")]
        public ActionResult<PageConfigDto> GetConfig()
        {
            Response.Headers.CacheControl = "public,max-age=3600";

            return Ok(_service.GetConfig());
        }
    }
}
