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
}
