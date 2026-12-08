using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.SiteDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/admin/site")]
    [ApiController]
    public class AdminSiteController : ControllerBase
    {
        private readonly ISiteAppearanceService _service;

        public AdminSiteController(ISiteAppearanceService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<SiteAppearanceDto>> Get(CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(cancellationToken));

        [HttpPatch]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<SiteAppearanceDto>> Edit([FromBody] EditSiteAppearanceDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(request, User.GetUserId(), cancellationToken));

        [HttpPut("palettes/{mode}")]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<SiteAppearanceDto>> EditPalette(string mode, [FromBody] EditThemePaletteDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditPaletteAsync(mode, request, User.GetUserId(), cancellationToken));
    }
}