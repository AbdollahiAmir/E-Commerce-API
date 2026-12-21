using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.SiteDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.ISiteServices;

namespace Shop_API.Controllers.SiteControllers
{
    [Route("api/admin/site")]
    [ApiController]
    public class AdminSiteController : ControllerBase
    {
        private readonly ISiteAppearanceService _service;
        private readonly IStoreProfileService _profile;

        public AdminSiteController(ISiteAppearanceService service, IStoreProfileService profile)
        {
            _service = service;
            _profile = profile;
        }

        [HttpGet("profile")]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<StoreProfileDto>> GetProfile(CancellationToken cancellationToken)
            => Ok(await _profile.GetAsync(cancellationToken));

        [HttpPut("profile")]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<StoreProfileDto>> EditProfile([FromBody] EditStoreProfileDto request, CancellationToken cancellationToken)
            => Ok(await _profile.EditAsync(request, User.GetUserId(), cancellationToken));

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

        [HttpDelete("palettes/{mode}")]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<SiteAppearanceDto>> ResetPalette(string mode, [FromQuery] string rowVersion, CancellationToken cancellationToken)
            => Ok(await _service.ResetPaletteAsync(mode, rowVersion, User.GetUserId(), cancellationToken));
    }
}
