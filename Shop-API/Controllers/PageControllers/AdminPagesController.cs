using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.IServices.IPageServices;

namespace Shop_API.Controllers.PageControllers
{
    [Route("api/admin/pages")]
    [ApiController]
    public class AdminPagesController : ControllerBase
    {
        private readonly IPageService _service;
        public AdminPagesController(IPageService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Pages.View)]
        public async Task<IActionResult> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null, [FromQuery] string? type = null, [FromQuery] bool? isActive = null,
            CancellationToken cancellationToken = default) =>
            Ok(await _service.GetPagedAsync(page, pageSize, search, type, isActive, cancellationToken));

        [HttpGet("config")]
        [HasPermission(Permissions.Pages.View)]
        public ActionResult<PageConfigDto> GetConfig() => Ok(_service.GetConfig());

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Pages.View)]
        public async Task<ActionResult<AdminPageDto>> GetById(int id, CancellationToken cancellationToken) =>
            Ok(await _service.GetByIdAsync(id, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Create([FromBody] SavePageDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Edit(int id, [FromBody] EditPageDto request, CancellationToken cancellationToken) =>
            Ok(await _service.EditAsync(User.GetUserId(), id, request, cancellationToken));

        [HttpPatch("{id:int}/active")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> SetActive(int id, [FromBody] PageStatusRequestDto request, CancellationToken cancellationToken) =>
            Ok(await _service.SetActiveAsync(User.GetUserId(), id, request.IsActive, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}