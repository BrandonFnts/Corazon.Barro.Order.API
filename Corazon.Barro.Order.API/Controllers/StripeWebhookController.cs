using Corazon.Barro.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace Corazon.Barro.Order.API.Controllers
{
    [Route("api/order/payment-webhook")]
    [ApiController]
    [AllowAnonymous]
    public class StripeWebhookController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<StripeWebhookController> _logger;

        public StripeWebhookController(IOrderService orderService, ILogger<StripeWebhookController> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> HandleStripeWebhook()
        {
            string json;
            using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            {
                json = await reader.ReadToEndAsync();
            }

            var stripeSignature = Request.Headers["Stripe-Signature"];

            if (string.IsNullOrEmpty(stripeSignature))
            {
                _logger.LogWarning("Webhook recibido sin Stripe-Signature.");
                return BadRequest(new { Message = "Firma de Webhook no encontrada." });
            }

            var response = await _orderService.HandlePaymentWebhookAsync(json, stripeSignature);

            if (!response.IsSuccess)
            {
                return BadRequest(response);
            }

            return Ok();
        }
    }
}
