using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Logics.IServices.IProductServices;

namespace Shop_API.Controllers.ProductControllers
{
    [Route("api/products/{productId:int}/files")]
    [ApiController]
    public class ProductFilesController : ControllerBase
    {
        private const long MaxRequestBytes = 525L * 1024 * 1024;

        private readonly IProductFileService _service;

        public ProductFilesController(IProductFileService service) => _service = service;

        [HttpGet]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<IReadOnlyList<ProductFileDto>>> Get(int productId, CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(productId, cancellationToken));

        [HttpPost]
        [HasPermission(Permissions.Products.Edit)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
        public async Task<ActionResult<ProductFileDto>> Upload(int productId, [FromForm] UploadProductFileDto request, CancellationToken cancellationToken)
            => Ok(await _service.UploadAsync(productId, request, cancellationToken));

        [HttpPost("link")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<ActionResult<ProductFileDto>> AddLink(int productId, [FromBody] AddProductLinkDto request, CancellationToken cancellationToken)
            => Ok(await _service.AddLinkAsync(productId, request, cancellationToken));

        [HttpDelete("{fileId:int}")]
        [HasPermission(Permissions.Products.Edit)]
        public async Task<IActionResult> Delete(int productId, int fileId, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(productId, fileId, cancellationToken);

            return NoContent();
        }
    }
}
