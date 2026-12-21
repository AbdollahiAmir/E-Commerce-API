using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.DTOs.CartDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.ICartServices;

namespace Shop_API.Controllers.CartControllers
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
}
