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
    [Route("api/cart")]
    [ApiController]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly ICartService _service;

        public CartController(ICartService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(User.GetUserId(), cancellationToken));

        [HttpPut("items/{variantId:int}")]
        public async Task<ActionResult<CartDto>> SetItem(int variantId, [FromBody] SetCartItemDto request, CancellationToken cancellationToken)
            => Ok(await _service.SetItemAsync(User.GetUserId(), variantId, request.Quantity, cancellationToken));

        [HttpDelete("items/{variantId:int}")]
        public async Task<ActionResult<CartDto>> RemoveItem(int variantId, CancellationToken cancellationToken)
            => Ok(await _service.RemoveItemAsync(User.GetUserId(), variantId, cancellationToken));

        [HttpDelete]
        public async Task<IActionResult> Clear(CancellationToken cancellationToken)
        {
            await _service.ClearAsync(User.GetUserId(), cancellationToken);

            return NoContent();
        }

        [HttpPost("merge")]
        public async Task<ActionResult<MergeCartResultDto>> Merge([FromBody] MergeCartDto request, CancellationToken cancellationToken)
            => Ok(await _service.MergeAsync(User.GetUserId(), request, cancellationToken));
    }

    [Route("api/orders")]
    [ApiController]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly IPaymentService _paymentService;

        public OrdersController(IOrderService orderService, IPaymentService paymentService)
        {
            _orderService = orderService;
            _paymentService = paymentService;
        }

        [HttpGet("preview")]
        public async Task<ActionResult<CheckoutPreviewDto>> Preview([FromQuery] int addressId, [FromQuery] string? discountCode, CancellationToken cancellationToken)
            => Ok(await _orderService.PreviewAsync(User.GetUserId(), addressId, discountCode, cancellationToken));

        [HttpPost]
        [EnableRateLimiting(RateLimitPolicies.Checkout)]
        public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto request, CancellationToken cancellationToken)
        {
            var result = await _orderService.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<OrderListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] OrderStatus? status = null, CancellationToken cancellationToken = default)
            => Ok(await _orderService.GetPagedAsync(User.GetUserId(), page, pageSize, status, null, null, cancellationToken));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _orderService.GetByIdAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost("{id:int}/cancel")]
        public async Task<ActionResult<OrderDto>> Cancel(int id, CancellationToken cancellationToken)
            => Ok(await _orderService.CancelByCustomerAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost("{id:int}/pay")]
        [EnableRateLimiting(RateLimitPolicies.Checkout)]
        public async Task<ActionResult<StartPaymentDto>> Pay(int id, CancellationToken cancellationToken)
            => Ok(await _paymentService.StartAsync(User.GetUserId(), id, cancellationToken));
    }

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

    [Route("api/payments")]
    [ApiController]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _service;
        private readonly ZarinpalOptions _options;

        public PaymentsController(IPaymentService service, IOptions<ZarinpalOptions> options)
        {
            _service = service;
            _options = options.Value;
        }

        [HttpGet("zarinpal/callback")]
        [AllowAnonymous]
        public async Task<IActionResult> Callback([FromQuery(Name = "Authority")] string authority, CancellationToken cancellationToken)
        {
            var result = await _service.HandleCallbackAsync(authority, cancellationToken);

            if (string.IsNullOrWhiteSpace(_options.ResultUrl))
            {
                return Ok(result);
            }

            return Redirect(QueryHelpers.AddQueryString(_options.ResultUrl, new Dictionary<string, string?>
            {
                ["orderId"] = result.OrderId.ToString(),
                ["result"] = result.Result
            }));
        }
    }
}