using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;
using Shop_API.Models.OrderModels;
using Shop_API.Options;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/admin/orders")]
    [ApiController]
    public class AdminOrdersController : ControllerBase
    {
        private readonly IOrderService _service;

        public AdminOrdersController(IOrderService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Orders.View)]
        public async Task<ActionResult<PagedResult<OrderListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] OrderStatus? status = null, [FromQuery] int? userId = null, [FromQuery] bool? refundRequired = null, [FromQuery] OrderSearchDto? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(userId, page, pageSize, status, refundRequired, search, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Orders.View)]
        public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(null, id, cancellationToken));

        [HttpPatch("{id:int}/status")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<OrderDto>> ChangeStatus(int id, [FromBody] EditOrderStatusDto request, CancellationToken cancellationToken)
            => Ok(await _service.ChangeStatusAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPatch("{id:int}/tracking-code")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<OrderDto>> EditTrackingCode(int id, [FromBody] EditTrackingCodeDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditTrackingCodeAsync(id, User.GetUserId(), request, cancellationToken));

        [HttpPost("{id:int}/payments/{paymentId:int}/refunded")]
        [HasPermission(Permissions.Orders.Manage)]
        public async Task<ActionResult<OrderDto>> MarkRefunded(int id, int paymentId, [FromBody] MarkRefundedDto request, CancellationToken cancellationToken)
            => Ok(await _service.MarkRefundedAsync(id, paymentId, User.GetUserId(), request, cancellationToken));
    }
}
