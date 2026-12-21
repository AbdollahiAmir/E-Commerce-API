using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.SettingDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.ISettingServices;

namespace Shop_API.Controllers.SettingControllers
{
    [Route("api/admin/settings")]
    [ApiController]
    public class SettingsController : ControllerBase
    {
        private readonly ISettingService _service;

        public SettingsController(ISettingService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<IReadOnlyList<SettingDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _service.GetAllAsync(cancellationToken));

        [HttpPut("{key}")]
        [HasPermission(Permissions.Settings.Manage)]
        public async Task<ActionResult<SettingDto>> Edit(string key, [FromBody] EditSettingDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(key, request.Value!.Value, User.GetUserId(), cancellationToken));
    }
}