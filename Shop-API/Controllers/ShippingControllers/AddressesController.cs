using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IShippingServices;

namespace Shop_API.Controllers.ShippingControllers
{
    [Route("api/addresses")]
    [ApiController]
    [Authorize]
    public class AddressesController : ControllerBase
    {
        private readonly IAddressService _service;

        public AddressesController(IAddressService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _service.GetAllAsync(User.GetUserId(), cancellationToken));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<AddressDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(User.GetUserId(), id, cancellationToken));

        [HttpPost]
        public async Task<ActionResult<AddressDto>> Create([FromBody] CreateAddressDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<AddressDto>> Edit(int id, [FromBody] EditAddressDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(User.GetUserId(), id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(User.GetUserId(), id, cancellationToken);

            return NoContent();
        }
    }
}
