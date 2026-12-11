using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop_API.DTOs.DashboardDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IAuthServices;

namespace Shop_API.Controllers.AuthControllers
{
    [Route("api/me/shortcuts")]
    [ApiController]
    [Authorize]
    public class DashboardShortcutsController : ControllerBase
    {
        private readonly IDashboardShortcutService _service;

        public DashboardShortcutsController(IDashboardShortcutService service) => _service = service;

        [HttpGet("catalog")]
        public async Task<ActionResult<List<ShortcutDto>>> GetCatalog(CancellationToken cancellationToken)
            => Ok(await _service.GetCatalogAsync(User.GetUserId(), cancellationToken));

        [HttpGet]
        public async Task<ActionResult<ShortcutSelectionDto>> Get(CancellationToken cancellationToken)
            => Ok(await _service.GetAsync(User.GetUserId(), cancellationToken));

        [HttpPut]
        public async Task<ActionResult<ShortcutSelectionDto>> Save([FromBody] SaveShortcutsDto request, CancellationToken cancellationToken)
            => Ok(await _service.SaveAsync(User.GetUserId(), request.Keys, cancellationToken));
    }
}
