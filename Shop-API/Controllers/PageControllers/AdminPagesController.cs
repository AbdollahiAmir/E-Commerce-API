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
    [Route("api/admin/pages")]
    [ApiController]
    public class AdminPagesController : ControllerBase
    {
        private readonly IPageService _service;

        public AdminPagesController(IPageService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Pages.View)]
        public async Task<ActionResult<PagedResult<AdminPageListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? status = null, [FromQuery] string? kind = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, status, kind, cancellationToken));

        [HttpGet("config")]
        [HasPermission(Permissions.Pages.View)]
        public ActionResult<PageConfigDto> GetConfig() => Ok(_service.GetConfig());

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Pages.View)]
        public async Task<ActionResult<AdminPageDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(id, cancellationToken));

        [HttpPost("preview")]
        [HasPermission(Permissions.Pages.View)]
        [EnableRateLimiting(RateLimitPolicies.Public)]
        public async Task<ActionResult<PublicPageDto>> Preview([FromBody] SavePageDto request, CancellationToken cancellationToken)
        {
            Response.Headers.CacheControl = "no-store";

            return Ok(await _service.PreviewAsync(request, cancellationToken));
        }

        [HttpPost]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Create([FromBody] SavePageDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}/content")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> SaveLockedContent(int id, [FromBody] SaveLockedPageContentDto request, CancellationToken cancellationToken)
            => Ok(await _service.SaveLockedContentAsync(User.GetUserId(), id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);

            return NoContent();
        }

        [HttpPut("{id:int}")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Edit(int id, [FromBody] EditPageDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(User.GetUserId(), id, request, cancellationToken));

        [HttpPost("{id:int}/publish")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Publish(int id, [FromBody] PageStatusRequestDto? request, CancellationToken cancellationToken)
            => Ok(await _service.SetPublishedAsync(User.GetUserId(), id, true, request?.RowVersion, cancellationToken));

        [HttpPost("{id:int}/unpublish")]
        [HasPermission(Permissions.Pages.Manage)]
        public async Task<ActionResult<AdminPageDto>> Unpublish(int id, [FromBody] PageStatusRequestDto? request, CancellationToken cancellationToken)
            => Ok(await _service.SetPublishedAsync(User.GetUserId(), id, false, request?.RowVersion, cancellationToken));

    }
}
