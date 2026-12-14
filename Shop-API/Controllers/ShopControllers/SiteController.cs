using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using Shop_API.DTOs.SiteDTOs;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/site")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class SiteController : ControllerBase
    {
        private readonly ISiteAppearanceService _service;
        private readonly IStoreProfileService _profile;

        public SiteController(ISiteAppearanceService service, IStoreProfileService profile)
        {
            _service = service;
            _profile = profile;
        }

        private async Task<(string Version, bool NotModified)> RevalidateAsync(CancellationToken cancellationToken)
        {
            var version = await _service.GetVersionAsync(cancellationToken);

            var etag = $"W/\"site-{version}\"";

            Response.Headers.ETag = etag;

            Response.Headers.CacheControl = "public,max-age=0,must-revalidate";

            var matched = Request.Headers.IfNoneMatch.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(etag);

            return (version, matched);
        }

        [HttpGet]
        public async Task<ActionResult<PublicSiteDto>> Get(CancellationToken cancellationToken)
        {
            var (version, notModified) = await RevalidateAsync(cancellationToken);

            if (notModified)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            var site = await _service.GetPublicAsync(cancellationToken);

            site.Version = version;

            site.Profile = await _profile.GetPublicAsync(cancellationToken);

            return Ok(site);
        }

        [HttpGet("theme.css")]
        public async Task<IActionResult> GetThemeCss(CancellationToken cancellationToken)
        {
            var (_, notModified) = await RevalidateAsync(cancellationToken);

            if (notModified)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            return Content(await _service.GetThemeCssAsync(cancellationToken), "text/css; charset=utf-8");
        }

        [HttpGet("favicon.png")]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> GetFavicon([FromQuery] int size = 32, CancellationToken cancellationToken = default)
            => File(await _service.GetFaviconPngAsync(size, cancellationToken), "image/png");
    }
}
