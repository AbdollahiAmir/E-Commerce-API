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
}
