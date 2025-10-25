
using Corazon.Barro.Application.DTOs;

namespace Corazon.Barro.Application.Interfaces
{
    public interface IPaymentService
    {
        Task<PaymentIntentResponseDto?> CreatePaymentIntentAsync(decimal amount, string orderId);
    }
}
