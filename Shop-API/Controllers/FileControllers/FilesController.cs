using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.FileDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IFileServices;

namespace Shop_API.Controllers.FileControllers
{
    [Route("api/files")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private const long MaxRequestBytes = 525L * 1024 * 1024;

        private readonly IFileService _service;

        public FilesController(IFileService service) => _service = service;

        [HttpPost]
        [HasPermission(Permissions.FilePicker)]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
        public async Task<ActionResult<FileDto>> Upload([FromForm] FileUploadRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _service.UploadAsync(request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpGet]
        [HasPermission(Permissions.FilePicker)]
        public async Task<ActionResult<PagedResult<FileListDto>>> GetPaged([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? extension = null, [FromQuery] bool? unused = null, CancellationToken cancellationToken = default)
            => Ok(await _service.GetPagedAsync(page, pageSize, search, extension, unused, cancellationToken));

        [HttpGet("settings")]
        [HasPermission(Permissions.FilePicker)]
        public ActionResult<FileSettingsDto> GetSettings()
            => Ok(_service.GetSettings());

        [HttpGet("{id:guid}")]
        [HasPermission(Permissions.FilePicker)]
        public async Task<ActionResult<FileDto>> GetById(Guid id, CancellationToken cancellationToken)
            => Ok(await _service.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("فایل مورد نظر یافت نشد."));

        [HttpPatch("{id:guid}")]
        [HasPermission(Permissions.Files.Manage)]
        public async Task<ActionResult<FileDto>> Update(Guid id, [FromBody] UpdateFileDto request, CancellationToken cancellationToken)
            => Ok(await _service.UpdateAsync(id, request, cancellationToken));

        [HttpGet("{id:guid}/download")]
        [HasPermission(Permissions.FilePicker)]
        public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
        {
            var result = await _service.OpenAsync(id, cancellationToken)
                ?? throw new NotFoundException("فایل مورد نظر یافت نشد.");

            return File(result.Stream, result.ContentType, result.FileName, enableRangeProcessing: true);
        }

        [HttpDelete("{id:guid}")]
        [HasPermission(Permissions.Files.Manage)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            await _service.DeleteAsync(id, cancellationToken);

            return NoContent();
        }
    }
}
