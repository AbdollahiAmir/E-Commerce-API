using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
    [ApiController]
    [Authorize]
    public class ReturnsController : ControllerBase
    {
        private readonly IReturnService _service;

        public ReturnsController(IReturnService service) => _service = service;

        [HttpPost("api/orders/{orderId:int}/returns")]
        [EnableRateLimiting(RateLimitPolicies.Returns)]
        public async Task<ActionResult<ReturnDto>> Create(int orderId, [FromBody] CreateReturnDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), orderId, request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpGet("api/returns")]
        public async Task<ActionResult<PagedResult<ReturnListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] ReturnStatus? status = null, [FromQuery] int? orderId = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(User.GetUserId(), page, pageSize, status, orderId, cancellationToken));

        [HttpGet("api/returns/{id:int}")]
        public async Task<ActionResult<ReturnDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost("api/returns/{id:int}/cancel")]
        public async Task<ActionResult<ReturnDto>> Cancel(int id, CancellationToken cancellationToken)
            => Ok(await _service.CancelAsync(User.GetUserId(), id, cancellationToken));
    }
}
