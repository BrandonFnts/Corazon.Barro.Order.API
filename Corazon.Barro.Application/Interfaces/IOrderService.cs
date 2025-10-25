using Corazon.Barro.Application.DTOs;

namespace Corazon.Barro.Application.Interfaces
{
    public interface IOrderService
    {
        Task<ResponseDto> CreateOrderAsync(OrderCreateRequestDto request, string userId);
        Task<ResponseDto> GetOrderByIdAsync(int orderId, string userId);
        Task<ResponseDto> GetOrdersByUserIdAsync(string userId);
        Task<ResponseDto> HandlePaymentWebhookAsync(string json, string stripeSignature);
    }
}
