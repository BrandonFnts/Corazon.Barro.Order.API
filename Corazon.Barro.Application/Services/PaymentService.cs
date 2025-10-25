using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Corazon.Barro.Application.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(IHttpClientFactory httpClientFactory, ILogger<PaymentService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<PaymentIntentResponseDto?> CreatePaymentIntentAsync(decimal amount, string orderId)
        {
            var client = _httpClientFactory.CreateClient("Stripe");
            var amountInCents = (long)(amount * 100);

            var requestBody = new List<KeyValuePair<string, string>>
        {
            new("amount", amountInCents.ToString()),
            new("currency", "mxn"),
            new("automatic_payment_methods[enabled]", "true"),
            new($"metadata[order_id]", orderId)
        };

            try
            {
                var content = new FormUrlEncodedContent(requestBody);
                var response = await client.PostAsync("v1/payment_intents", content);

                var responseString = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Error creando PaymentIntent: {Response}", responseString);
                    return null;
                }

                var jObject = JObject.Parse(responseString);

                string? clientSecret = jObject.Value<string>("client_secret");
                string? paymentIntentId = jObject.Value<string>("id");

                if (string.IsNullOrEmpty(clientSecret) || string.IsNullOrEmpty(paymentIntentId))
                {
                    _logger.LogError("Error parseando respuesta de Stripe: client_secret o id nulos.");
                    return null;
                }

                return new PaymentIntentResponseDto
                {
                    ClientSecret = clientSecret,
                    PaymentIntentId = paymentIntentId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error llamando a Stripe API (CreatePaymentIntentAsync)");
                return null;
            }
        }
    }
}
