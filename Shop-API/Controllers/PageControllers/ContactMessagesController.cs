using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.PageDTOs;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IPageServices;

namespace Shop_API.Controllers.PageControllers
{
    [Route("api/contact-messages")]
    [ApiController]
    [AllowAnonymous]
    public class ContactMessagesController : ControllerBase
    {
        private readonly IContactMessageService _service;

        public ContactMessagesController(IContactMessageService service) => _service = service;

        [HttpPost]
        [EnableRateLimiting(RateLimitPolicies.Contact)]
        public async Task<IActionResult> Submit([FromBody] SubmitContactMessageDto request, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(request.Website))
            {
                return Accepted();
            }

            await _service.SubmitAsync(request, ClientInfoHelper.Ip(HttpContext), ClientInfoHelper.UserAgent(HttpContext), cancellationToken);

            return Accepted();
        }
    }
}
