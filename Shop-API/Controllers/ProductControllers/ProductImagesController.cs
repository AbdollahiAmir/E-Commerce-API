using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ProductDTOs;
using Shop_API.Logics.IServices.IProductServices;

namespace Shop_API.Controllers.ProductControllers
{
    [Route("api/products/{productId:int}/images")]
    [ApiController]
    public class ProductImagesController : ControllerBase
    {
        private readonly IProductImageService _productImageService;

        public ProductImagesController(IProductImageService productImageService)
        {
            _productImageService = productImageService;
        }

        [HttpPost]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductImageDto>> Add(int productId, [FromBody] AddProductImageDto request, CancellationToken cancellationToken)
        {
            var result = await _productImageService.AddAsync(productId, request, cancellationToken);

            return CreatedAtAction(nameof(GetAll), new { productId }, result);
        }

        [HttpGet]
        [HasPermission(Permissions.Products.View)]
        public async Task<ActionResult<IReadOnlyList<ProductImageDto>>> GetAll(int productId, CancellationToken cancellationToken)
        {
            var result = await _productImageService.GetAllAsync(productId, cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{imageId:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductImageDto>> Edit(int productId, int imageId, [FromBody] EditProductImageDto request, CancellationToken cancellationToken)
        {
            var result = await _productImageService.EditAsync(productId, imageId, request, cancellationToken);

            return Ok(result);
        }

        [HttpDelete("{imageId:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<IActionResult> Delete(int productId, int imageId, CancellationToken cancellationToken)
        {
            await _productImageService.DeleteAsync(productId, imageId, cancellationToken);

            return NoContent();
        }
    }
}