using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.ReturnDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IReturnServices;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ReturnModels;

namespace Shop_API.Controllers.ReturnControllers
{
    [Route("api/admin/returns")]
    [ApiController]
    public class AdminReturnsController : ControllerBase
    {
        private readonly IReturnService _service;

        public AdminReturnsController(IReturnService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Orders.View)]
        public async Task<ActionResult<PagedResult<ReturnListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] ReturnStatus? status = null, [FromQuery] int? orderId = null, [FromQuery] int? userId = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(userId, page, pageSize, status, orderId, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Orders.View)]
        public async Task<ActionResult<ReturnDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(null, id, cancellationToken));

        [HttpPost("{id:int}/approve")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<ReturnDto>> Approve(int id, [FromBody] ApproveReturnDto request, CancellationToken cancellationToken)
            => Ok(await _service.ApproveAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPost("{id:int}/reject")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<ReturnDto>> Reject(int id, [FromBody] RejectReturnDto request, CancellationToken cancellationToken)
            => Ok(await _service.RejectAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPost("{id:int}/close")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<ReturnDto>> Close(int id, [FromBody] CloseReturnDto request, CancellationToken cancellationToken)
            => Ok(await _service.CloseAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPost("{id:int}/receive")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<ReturnDto>> Receive(int id, [FromBody] ReceiveReturnDto request, CancellationToken cancellationToken)
            => Ok(await _service.ReceiveAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPost("{id:int}/refund")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<ReturnDto>> Refund(int id, [FromBody] RefundReturnDto request, CancellationToken cancellationToken)
            => Ok(await _service.RefundAsync(id, User.GetUserId(), request, cancellationToken));
    }
}
