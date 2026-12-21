using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Constants;
using Shop_API.DTOs.DownloadDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IDownloadServices;

namespace Shop_API.Controllers.DownloadControllers
{
    [Route("api/downloads")]
    [ApiController]
    [Authorize]
    public class DownloadsController : ControllerBase
    {
        private readonly IDownloadService _service;

        public DownloadsController(IDownloadService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<PurchasedDownloadDto>>> GetMine(CancellationToken cancellationToken)
            => Ok(await _service.GetMineAsync(User.GetUserId(), cancellationToken));

        [HttpPost("{orderItemId:int}/files/{fileId:int}")]
        [EnableRateLimiting(RateLimitPolicies.Checkout)]
        public async Task<ActionResult<DownloadLinkDto>> CreateLink(int orderItemId, int fileId, CancellationToken cancellationToken)
        {
            var (externalUrl, token) = await _service.CreateLinkAsync(User.GetUserId(), orderItemId, fileId, cancellationToken);

            return Ok(new DownloadLinkDto
            {
                Url = externalUrl ?? Url.Action(nameof(Download), null, new { token }, Request.Scheme)!,
                IsExternal = externalUrl != null
            });
        }

        [HttpGet("file")]
        [AllowAnonymous]
        public async Task<IActionResult> Download([FromQuery] string token, CancellationToken cancellationToken)
        {
            var (stream, fileName) = await _service.OpenAsync(token, cancellationToken);

            return File(stream, "application/octet-stream", fileName, enableRangeProcessing: true);
        }
    }
}
