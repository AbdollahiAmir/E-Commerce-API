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
}
