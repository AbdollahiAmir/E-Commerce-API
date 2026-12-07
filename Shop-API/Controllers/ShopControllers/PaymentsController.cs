using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.CartDTOs;
using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.OrderDTOs;
using Shop_API.Logics.Helpers;
using Shop_API.Logics.IServices.IShopServices;
using Shop_API.Models.OrderModels;
using Shop_API.Options;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/payments")]
    [ApiController]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _service;
        private readonly ZarinpalOptions _options;

        public PaymentsController(IPaymentService service, IOptions<ZarinpalOptions> options)
        {
            _service = service;
            _options = options.Value;
        }

        [HttpGet("zarinpal/callback")]
        [AllowAnonymous]
        public async Task<IActionResult> Callback([FromQuery(Name = "Authority")] string authority, CancellationToken cancellationToken)
        {
            var result = await _service.HandleCallbackAsync(authority, cancellationToken);

            if (string.IsNullOrWhiteSpace(_options.ResultUrl))
            {
                return Ok(result);
            }

            return Redirect(QueryHelpers.AddQueryString(_options.ResultUrl, new Dictionary<string, string?>
            {
                ["orderId"] = result.OrderId.ToString(),
                ["result"] = result.Result
            }));
        }
    }
}
