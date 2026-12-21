using Microsoft.Extensions.Options;
using Shop_API.Exceptions;
using Shop_API.Logics.IServices.IPaymentServices;
using Shop_API.Options;
using System.Text.Json;

namespace Shop_API.Logics.Services.PaymentServices
{
    public class ZarinpalGateway : IPaymentGateway
    {
        private const string UnavailableMessage = "ارتباط با درگاه پرداخت برقرار نشد. کمی بعد دوباره تلاش کنید.";
        private const int Success = 100;
        private const int AlreadyVerified = 101;

        private static readonly int[] NotPaidCodes = [-51, -54, -55];

        private readonly HttpClient _client;
        private readonly ZarinpalOptions _options;
        private readonly ILogger<ZarinpalGateway> _logger;

        public ZarinpalGateway(HttpClient client, IOptions<ZarinpalOptions> options, ILogger<ZarinpalGateway> logger)
        {
            _client = client;
            _options = options.Value;
            _logger = logger;
        }

        private string BaseUrl => _options.Sandbox ? "https://sandbox.zarinpal.com" : "https://payment.zarinpal.com";

        public async Task<GatewayStartResult> StartAsync(long amount, int orderId, string mobile, CancellationToken cancellationToken = default)
        {
            var response = await SendAsync("/pg/v4/payment/request.json", new
            {
                merchant_id = _options.MerchantId,
                amount,
                currency = _options.Currency,
                callback_url = _options.CallbackUrl,
                description = $"سفارش شماره {orderId}",
                metadata = new { mobile, order_id = orderId.ToString() }
            }, cancellationToken);

            if (response.Code == Success
                && response.Data.TryGetProperty("authority", out var authority)
                && authority.GetString() is { Length: > 0 and <= 64 } value)
            {
                return new GatewayStartResult(value, $"{BaseUrl}/pg/StartPay/{Uri.EscapeDataString(value)}");
            }

            _logger.LogError("Zarinpal rejected the payment request of order {OrderId} with code {Code}.", orderId, response.Code);

            throw new PaymentGatewayException(UnavailableMessage);
        }

        public async Task<GatewayVerifyResult> VerifyAsync(string authority, long amount, CancellationToken cancellationToken = default)
        {
            var response = await SendAsync("/pg/v4/payment/verify.json", new
            {
                merchant_id = _options.MerchantId,
                amount,
                authority
            }, cancellationToken);

            if (response.Code is Success or AlreadyVerified)
            {
                long? refId = response.Data.TryGetProperty("ref_id", out var reference) && reference.ValueKind == JsonValueKind.Number
                    ? reference.GetInt64()
                    : null;

                var cardPan = response.Data.TryGetProperty("card_pan", out var card) && card.ValueKind == JsonValueKind.String
                    ? card.GetString()
                    : null;

                return new GatewayVerifyResult(true, refId, cardPan);
            }

            if (NotPaidCodes.Contains(response.Code))
            {
                return new GatewayVerifyResult(false, null, null);
            }

            _logger.LogError("Zarinpal verification of {Authority} returned unexpected code {Code}.", authority, response.Code);

            throw new PaymentGatewayException(UnavailableMessage);
        }

        private async Task<(int Code, JsonElement Data)> SendAsync(string path, object body, CancellationToken cancellationToken)
        {
            try
            {
                using var response = await _client.PostAsJsonAsync(BaseUrl + path, body, cancellationToken);

                var text = await response.Content.ReadAsStringAsync(cancellationToken);

                using var document = JsonDocument.Parse(text);

                foreach (var name in new[] { "data", "errors" })
                {
                    if (document.RootElement.TryGetProperty(name, out var element)
                        && element.ValueKind == JsonValueKind.Object
                        && element.TryGetProperty("code", out var code)
                        && code.TryGetInt32(out var value))
                    {
                        return (value, element.Clone());
                    }
                }

                _logger.LogError("Unreadable Zarinpal response with HTTP status {Status}.", (int)response.StatusCode);

                throw new PaymentGatewayException(UnavailableMessage);
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException
                || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogError(exception, "Zarinpal request failed.");

                throw new PaymentGatewayException(UnavailableMessage, exception);
            }
        }
    }
}
