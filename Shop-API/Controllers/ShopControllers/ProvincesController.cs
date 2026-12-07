using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/provinces")]
    [ApiController]
    public class ProvincesController : ControllerBase
    {
        private readonly ILocationService _service;

        public ProvincesController(ILocationService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<IReadOnlyList<ProvinceDto>>> GetAll(CancellationToken cancellationToken)
            => Ok(await _service.GetProvincesAsync(false, cancellationToken));

        [HttpGet("{id:int}/cities")]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<IReadOnlyList<CityDto>>> Cities(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetCitiesAsync(id, false, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<ProvinceDto>> Create([FromBody] CreateProvinceDto request, CancellationToken cancellationToken)
            => StatusCode(StatusCodes.Status201Created, await _service.CreateProvinceAsync(request, cancellationToken));

        [HttpPatch("{id:int}")]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<ActionResult<ProvinceDto>> Edit(int id, [FromBody] EditProvinceDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditProvinceAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Shipping.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteProvinceAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
