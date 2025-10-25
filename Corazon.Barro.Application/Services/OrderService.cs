using AutoMapper;
using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Application.Interfaces;
using Corazon.Barro.Domain.Entities;
using Corazon.Barro.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;

namespace Corazon.Barro.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepo;
        private readonly IProductService _productService;
        private readonly ICartService _cartService;
        private readonly IPaymentService _paymentService;
        private readonly IMapper _mapper;
        private readonly ILogger<OrderService> _logger;
        private readonly string _webhookSecret;

        public OrderService(
            IOrderRepository orderRepo,
            IProductService productService,
            ICartService cartService,
            IPaymentService paymentService,
            IMapper mapper,
            ILogger<OrderService> logger,
            IConfiguration configuration)
        {
            _orderRepo = orderRepo;
            _productService = productService;
            _cartService = cartService;
            _paymentService = paymentService;
            _mapper = mapper;
            _logger = logger;
            _webhookSecret = configuration["Stripe:WebhookSecret"]
                ?? throw new ArgumentNullException("Stripe:WebhookSecret no está configurado.");
        }

        public async Task<ResponseDto> CreateOrderAsync(OrderCreateRequestDto request, string userId)
        {
            var response = new ResponseDto();
            try
            {
                var cart = await _cartService.GetCartAsync(userId);
                if (cart == null || !cart.CartDetailsDtos.Any())
                    throw new InvalidOperationException("El carrito está vacío.");

                var productIds = cart.CartDetailsDtos.Select(d => d.ProductId);
                var validatedProducts = (await _productService.GetShoppingCartProductsAsync(productIds)).ToList();

                decimal totalCalculado = 0;

                foreach (var item in cart.CartDetailsDtos)
                {
                    var product = validatedProducts.FirstOrDefault(p => p.ProductId == item.ProductId);
                    if (product == null)
                        throw new InvalidOperationException($"El producto '{item.ProductDto.Name}' ya no está disponible.");

                    if (product.Price != item.ProductDto.Price)
                        throw new InvalidOperationException($"El precio de '{product.Name}' ha cambiado. Precio actual: ${product.Price}.");

                    if (product.Stock < item.Count)
                        throw new InvalidOperationException($"No hay stock suficiente para '{product.Name}'. Stock disponible: {product.Stock}.");

                    totalCalculado += product.Price * item.Count;
                }

                var orderHeader = _mapper.Map<OrderHeader>(request);
                orderHeader.UserId = userId;
                orderHeader.OrderTotal = totalCalculado;
                orderHeader.OrderStatus = "PendingPayment";
                orderHeader.OrderDate = DateTime.UtcNow;
                orderHeader.OrderDetails = _mapper.Map<List<OrderDetail>>(cart.CartDetailsDtos);

                var createdOrder = await _orderRepo.CreateOrderAsync(orderHeader);

                var paymentResponse = await _paymentService.CreatePaymentIntentAsync(
                    createdOrder.OrderTotal,
                    createdOrder.OrderHeaderId.ToString()
                );

                if (paymentResponse == null)
                    throw new Exception("Error al crear el intento de pago con Stripe.");

                response.Result = new
                {
                    ClientSecret = paymentResponse.ClientSecret,
                    PaymentIntentId = paymentResponse.PaymentIntentId,
                    OrderId = createdOrder.OrderHeaderId
                };
                response.Message = "Pedido creado, pendiente de pago.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en CreateOrderAsync para el usuario {UserId}", userId);
                response.IsSuccess = false;
                response.Message = ex.Message;
            }
            return response;
        }

        public async Task<ResponseDto> HandlePaymentWebhookAsync(string json, string stripeSignature)
        {
            var response = new ResponseDto();
            try
            {
                var stripeEvent = EventUtility.ConstructEvent(json, stripeSignature, _webhookSecret);

                PaymentIntent paymentIntent;

                switch (stripeEvent.Type)
                {
                    case Events.PaymentIntentSucceeded:
                        paymentIntent = (PaymentIntent)stripeEvent.Data.Object;
                        _logger.LogInformation("Webhook: PaymentIntent Succeeded {PaymentIntentId}", paymentIntent.Id);
                        await ProcessSuccessfulPayment(paymentIntent);
                        break;

                    case Events.PaymentIntentPaymentFailed:
                        paymentIntent = (PaymentIntent)stripeEvent.Data.Object;
                        _logger.LogWarning("Webhook: PaymentIntent Failed {PaymentIntentId}", paymentIntent.Id);
                        await ProcessFailedPayment(paymentIntent);
                        break;

                    default:
                        _logger.LogInformation("Webhook: Evento no manejado {EventType}", stripeEvent.Type);
                        break;
                }

                response.Result = true;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Error de validación de firma de Webhook Stripe.");
                response.IsSuccess = false;
                response.Message = "Firma de webhook inválida.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando Webhook.");
                response.IsSuccess = false;
                response.Message = "Error interno procesando el webhook.";
            }
            return response;
        }

        public async Task<ResponseDto> GetOrderByIdAsync(int orderId, string userId)
        {
            var response = new ResponseDto();
            try
            {
                var orderHeader = await _orderRepo.GetOrderByIdAsync(orderId);
                if (orderHeader == null)
                    throw new InvalidOperationException("Pedido no encontrado.");

                if (orderHeader.UserId != userId)
                    throw new UnauthorizedAccessException("No tiene permiso para ver este pedido.");

                response.Result = _mapper.Map<OrderHeaderResponseDto>(orderHeader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrderByIdAsync {OrderId}", orderId);
                response.IsSuccess = false;
                response.Message = ex.Message;
            }
            return response;
        }

        public async Task<ResponseDto> GetOrdersByUserIdAsync(string userId)
        {
            var response = new ResponseDto();
            try
            {
                var orders = await _orderRepo.GetOrdersByUserIdAsync(userId);
                response.Result = _mapper.Map<IEnumerable<OrderHeaderResponseDto>>(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetOrdersByUserIdAsync {UserId}", userId);
                response.IsSuccess = false;
                response.Message = ex.Message;
            }
            return response;
        }

        private async Task ProcessSuccessfulPayment(PaymentIntent paymentIntent)
        {
            if (!paymentIntent.Metadata.TryGetValue("order_id", out var orderIdStr) ||
                !int.TryParse(orderIdStr, out int orderId))
            {
                _logger.LogError("Webhook Succeeded: No se encontró order_id en metadatos para {PaymentIntentId}", paymentIntent.Id);
                return;
            }

            var orderHeader = await _orderRepo.GetOrderByIdForUpdateAsync(orderId);
            if (orderHeader == null)
            {
                _logger.LogError("Webhook Succeeded: No se encontró el Pedido {OrderId}", orderId);
                return;
            }

            if (orderHeader.OrderStatus == "Paid")
            {
                _logger.LogInformation("Webhook Succeeded: El pedido {OrderId} ya estaba procesado.", orderId);
                return;
            }

            orderHeader.OrderStatus = "Paid";
            orderHeader.PaymentIntentId = paymentIntent.Id;
            orderHeader.PaymentStatusMessage = "Payment Succeeded";
            await _orderRepo.UpdateOrderAsync(orderHeader);

            var stockItems = orderHeader.OrderDetails
                .Select(d => new StockUpdateDto { ProductId = d.ProductId, Quantity = d.Count })
                .ToList();

            bool stockUpdated = await _productService.DecreaseStockAsync(stockItems);
            if (!stockUpdated)
            {
                _logger.LogCritical("¡FALLO CRÍTICO! El pago se recibió para el Pedido {OrderId} pero NO se pudo descontar el stock.", orderId);
            }

            bool cartCleared = await _cartService.ClearCartAsync(orderHeader.UserId);
            if (!cartCleared)
            {
                _logger.LogWarning("Webhook Succeeded: No se pudo limpiar el carrito para el Usuario {UserId}", orderHeader.UserId);
            }
        }

        private async Task ProcessFailedPayment(PaymentIntent paymentIntent)
        {
            if (!paymentIntent.Metadata.TryGetValue("order_id", out var orderIdStr) ||
                !int.TryParse(orderIdStr, out int orderId))
            {
                _logger.LogError("Webhook Failed: No se encontró order_id en metadatos para {PaymentIntentId}", paymentIntent.Id);
                return;
            }

            var orderHeader = await _orderRepo.GetOrderByIdForUpdateAsync(orderId);
            if (orderHeader == null)
            {
                _logger.LogError("Webhook Failed: No se encontró el Pedido {OrderId}", orderId);
                return;
            }

            orderHeader.OrderStatus = "FailedPayment";
            orderHeader.PaymentIntentId = paymentIntent.Id;
            orderHeader.PaymentStatusMessage = paymentIntent.LastPaymentError?.Message ?? "Payment failed";
            await _orderRepo.UpdateOrderAsync(orderHeader);
        }
    }

    public static class Events
    {
        public const string PaymentIntentSucceeded = "payment_intent.succeeded";
        public const string PaymentIntentPaymentFailed = "payment_intent.payment_failed";
    }
}
