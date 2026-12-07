using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ShippingDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/locations")]
    [ApiController]
    [Authorize]
    public class LocationsController : ControllerBase
    {
        private readonly ILocationService _service;

        public LocationsController(ILocationService service) => _service = service;

        [HttpGet("provinces")]
        public async Task<ActionResult<IReadOnlyList<ProvinceDto>>> Provinces(CancellationToken cancellationToken)
            => Ok(await _service.GetProvincesAsync(true, cancellationToken));

        [HttpGet("provinces/{id:int}/cities")]
        public async Task<ActionResult<IReadOnlyList<CityDto>>> Cities(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetCitiesAsync(id, true, cancellationToken));
    }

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
