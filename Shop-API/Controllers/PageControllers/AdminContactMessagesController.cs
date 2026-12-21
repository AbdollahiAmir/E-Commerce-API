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
