using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers;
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

    [Route("api/pages")]
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Public)]
    public class PublicPagesController : ControllerBase
    {
        private readonly IPageService _service;

        public PublicPagesController(IPageService service) => _service = service;

        [HttpGet("{slug}")]
        public async Task<ActionResult<PublicPageDto>> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            var result = await _service.GetPublicAsync(slug, Request.Headers.IfNoneMatch.ToString(), cancellationToken);

            Response.Headers.ETag = result.ETag;
            Response.Headers.CacheControl = "public,max-age=60";

            if (result.NotModified)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            return Ok(result.Page);
        }
    }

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

    [Route("api/contact-messages")]
    [ApiController]
    [AllowAnonymous]
    public class ContactMessagesController : ControllerBase
    {
        private readonly IContactMessageService _service;

        public ContactMessagesController(IContactMessageService service) => _service = service;

        [HttpPost]
        [EnableRateLimiting(RateLimitPolicies.Contact)]
        public async Task<IActionResult> Submit([FromBody] SubmitContactMessageDto request, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(request.Website))
            {
                return Accepted();
            }

            await _service.SubmitAsync(request, ClientInfoHelper.Ip(HttpContext), ClientInfoHelper.UserAgent(HttpContext), cancellationToken);

            return Accepted();
        }
    }

    [Route("api/admin/contact-messages")]
    [ApiController]
    public class AdminContactMessagesController : ControllerBase
    {
        private readonly IContactMessageService _service;

        public AdminContactMessagesController(IContactMessageService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Contact.View)]
        public async Task<ActionResult<PagedResult<ContactMessageDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] bool? isRead = null, [FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, isRead, search, cancellationToken));

        [HttpGet("unread-count")]
        [HasPermission(Permissions.Contact.View)]
        public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
            => Ok(await _service.GetUnreadCountAsync(cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Contact.View)]
        public async Task<ActionResult<ContactMessageDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(id, cancellationToken));

        [HttpPost("{id:int}/read")]
        [HasPermission(Permissions.Contact.Manage)]
        public async Task<ActionResult<ContactMessageDto>> MarkRead(int id, CancellationToken cancellationToken)
            => Ok(await _service.SetReadAsync(User.GetUserId(), id, true, cancellationToken));

        [HttpPost("{id:int}/unread")]
        [HasPermission(Permissions.Contact.Manage)]
        public async Task<ActionResult<ContactMessageDto>> MarkUnread(int id, CancellationToken cancellationToken)
            => Ok(await _service.SetReadAsync(User.GetUserId(), id, false, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Contact.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
