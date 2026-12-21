using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.ProductDTOs;
using Shop_API.DTOs.VariantDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.IVariantServices;

namespace Shop_API.Controllers.VariantControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VariantsController : ControllerBase
    {
        private readonly IVariantService _variantService;

        public VariantsController(IVariantService variantService)
        {
            _variantService = variantService;
        }

        [HttpPost]
        [HasPermission(Permissions.Products.Create)]
        public async Task<ActionResult<VariantDto>> Create([FromBody] CreateVariantDto request, CancellationToken cancellationToken)
        {
            var result = await _variantService.CreateAsync(request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPost("batch/{productId:int}")]
        [HasPermission(Permissions.Products.Create)]
        public async Task<ActionResult<List<VariantDto>>> CreateBatch(int productId, [FromBody] List<CreateVariantDto> request, CancellationToken cancellationToken)
        {
            var result = await _variantService.CreateBatchAsync(productId, request, cancellationToken);

            return Ok(result);
        }

        [HttpGet]
        [HasPermission(Permissions.Products.View)]
        public async Task<ActionResult<PagedResult<VariantListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] int? productId = null, [FromQuery] bool? isActive = null, CancellationToken cancellationToken = default)
        {
            var result = await _variantService.GetPagedAsync(page, pageSize, search, productId, isActive, cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [HasPermission(Permissions.Products.View)]
        public async Task<ActionResult<VariantDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var result = await _variantService.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("نوع محصول مورد نظر یافت نشد.");

            return Ok(result);
        }

        [HttpPatch("{id:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<VariantDto>> Edit(int id, [FromBody] EditVariantDto request, CancellationToken cancellationToken)
        {
            var result = await _variantService.EditAsync(id, request, cancellationToken);

            return Ok(result);
        }

        [HttpPost("{id:int}/stock")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<VariantDto>> AdjustStock(int id, [FromBody] AdjustStockDto request, CancellationToken cancellationToken)
        {
            var result = await _variantService.AdjustStockAsync(id, request.Delta, cancellationToken);

            return Ok(result);
        }

        [HttpPost("{id:int}/active")]
        [HasPermission(Permissions.Products.Activate)]
        public async Task<ActionResult<VariantDto>> SetActive(int id, [FromBody] SetActiveDto request, CancellationToken cancellationToken)
        {
            var result = await _variantService.EditAsync(id, new EditVariantDto { IsActive = request.IsActive, RowVersion = request.RowVersion }, cancellationToken);

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [HasPermission(Permissions.Products.Delete)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _variantService.DeleteAsync(id, cancellationToken);

            return NoContent();
        }
    }
}