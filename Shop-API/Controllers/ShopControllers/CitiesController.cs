using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/cities")]
    [ApiController]
    public class CitiesController : ControllerBase
    {
        private readonly ILocationService _service;

        public CitiesController(ILocationService service) => _service = service;

        [HttpPost]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<CityDto>> Create([FromBody] CreateCityDto request, CancellationToken cancellationToken)
            => StatusCode(StatusCodes.Status201Created, await _service.CreateCityAsync(request, cancellationToken));

        [HttpPatch("{id:int}")]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<CityDto>> Edit(int id, [FromBody] EditCityDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditCityAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteCityAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
