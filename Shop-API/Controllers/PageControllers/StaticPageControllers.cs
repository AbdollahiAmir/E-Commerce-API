using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IPageServices;

namespace Shop_API.Controllers.PageControllers
{
    [Route("api/admin/static-pages")]
    [ApiController]
    public class AdminStaticPagesController : ControllerBase
    {
        private readonly IStaticPageService _service;

        public AdminStaticPagesController(IStaticPageService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Pages.View)]
        public ActionResult<IReadOnlyList<string>> GetKeys() => Ok(_service.GetKeys());

        [HttpGet("{page}")]
        [HasPermission(Permissions.Pages.View)]
        public async Task<ActionResult<StaticPageContentDto>> Get(string page, CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(page, cancellationToken));

        [HttpPut("{page}")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<StaticPageContentDto>> Save(string page, [FromBody] SaveStaticPageContentDto request, CancellationToken cancellationToken)
            => Ok(await _service.SaveAsync(User.GetUserId(), page, request, cancellationToken));
    }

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
