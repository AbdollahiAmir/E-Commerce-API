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

        [HttpGet]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ActionResult<PublicSiteDto>> Get(CancellationToken cancellationToken)
        {
            var site = await _service.GetPublicAsync(cancellationToken);

            site.Profile = await _profile.GetPublicAsync(cancellationToken);

            return Ok(site);
        }

        [HttpGet("theme.css")]
        [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
        public async Task<ContentResult> GetThemeCss(CancellationToken cancellationToken)
            => Content(await _service.GetThemeCssAsync(cancellationToken), "text/css; charset=utf-8");

        [HttpGet("favicon.png")]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> GetFavicon([FromQuery] int size = 32, CancellationToken cancellationToken = default)
            => File(await _service.GetFaviconPngAsync(size, cancellationToken), "image/png");
    }
}
