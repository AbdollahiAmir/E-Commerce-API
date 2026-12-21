using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IProductServices;

namespace Shop_API.Controllers.DownloadControllers
{
    [Route("api/products/{productId:int}/files")]
    [ApiController]
    public class ProductFilesController : ControllerBase
    {
        private readonly IProductFileService _service;

        public ProductFilesController(IProductFileService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<IReadOnlyList<ProductFileDto>>> Get(int productId, CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(productId, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductFileDto>> Attach(int productId, [FromBody] AttachProductFileDto request, CancellationToken cancellationToken)
            => Ok(await _service.AttachAsync(productId, request, cancellationToken));

        [HttpPost("link")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductFileDto>> AddLink(int productId, [FromBody] AddProductLinkDto request, CancellationToken cancellationToken)
            => Ok(await _service.AddLinkAsync(productId, request, cancellationToken));

        [HttpPatch("{fileId:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductFileDto>> Update(int productId, int fileId, [FromBody] UpdateProductFileDto request, CancellationToken cancellationToken)
            => Ok(await _service.UpdateAsync(productId, fileId, request, cancellationToken));

        [HttpDelete("{fileId:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<IActionResult> Delete(int productId, int fileId, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(productId, fileId, cancellationToken);

            return NoContent();
        }
    }
}
