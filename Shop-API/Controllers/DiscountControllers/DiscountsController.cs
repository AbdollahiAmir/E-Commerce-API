using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.DiscountDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDiscountServices;

namespace Shop_API.Controllers.DiscountControllers
{
    [Route("api/admin/discounts")]
    [ApiController]
    public class AdminDiscountsController : ControllerBase
    {
        private readonly IDiscountService _service;

        public AdminDiscountsController(IDiscountService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Discounts.View)]
        public async Task<ActionResult<PagedResult<DiscountListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool? isActive = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, isActive, cancellationToken));

        [HttpGet("lookups/customers")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<PagedResult<CustomerLookupDto>>> SearchCustomers([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
            => Ok(await _service.SearchCustomersAsync(search, page, pageSize, cancellationToken));

        [HttpGet("lookups/categories")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<List<DiscountCategoryDto>>> SearchCategories([FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.SearchCategoriesAsync(search, cancellationToken));

        [HttpGet("lookups/brands")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<List<DiscountBrandDto>>> SearchBrands([FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.SearchBrandsAsync(search, cancellationToken));

        [HttpGet("lookups/products")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<List<DiscountProductDto>>> SearchProducts([FromQuery] string? search = null, CancellationToken cancellationToken = default)
            => Ok(await _service.SearchProductsAsync(search, cancellationToken));

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Discounts.View)]
        public async Task<ActionResult<DiscountDto>> GetById(int id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(id, cancellationToken));

        [HttpGet("{id:int}/usages")]
        [HasPermission(Permissions.Discounts.View)]
        public async Task<ActionResult<PagedResult<DiscountUsageDto>>> GetUsages(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
            => Ok(await _service.GetUsagesAsync(id, page, pageSize, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<DiscountDto>> Create([FromBody] SaveDiscountDto request, CancellationToken cancellationToken)
        {
            var result = await _service.CreateAsync(User.GetUserId(), request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id:int}")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<ActionResult<DiscountDto>> Edit(int id, [FromBody] EditDiscountDto request, CancellationToken cancellationToken)
            => Ok(await _service.EditAsync(id, request, cancellationToken));

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Discounts.Manage)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
